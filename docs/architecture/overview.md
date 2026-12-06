# Arquitetura — visão geral

> Mapa dos módulos; os núcleos de telas (etapa 3), de áudio (etapa 4), a camada de modos (etapa 5) a bandeja/painel (etapa 6), a janela de configurações (7a), o início com o Windows (7b) e a publicação do `.exe` (7c, `tools/publish.ps1`) já existem.

| Módulo | Responsabilidade | Depende de |
|---|---|---|
| Núcleo de telas (`src/CouchMode.Core/Displays`) | Listar telas (inclusive desativadas), ativar, desativar e definir a principal; marca telas virtuais | API CCD do Windows |
| Núcleo de áudio | Listar saídas, trocar o padrão de mídia (e, opcionalmente, o de comunicação), lembrar a saída anterior; oculta dispositivos virtuais por padrão | API do Windows |
| Modos (`src/CouchMode.Core/Modes`) | Aplicar Modo TV / Normal: ativa a tela, espera a saída de áudio da TV aparecer, troca o áudio; ao sair do Modo TV, restaura o anterior | Núcleo de telas, núcleo de áudio, configurações |
| Bandeja e painel (`src/CouchMode.App`) | Ícone, menu do botão direito, painel, notificações, tema, instância única | Modos, núcleos |
| Configurações | Ler/gravar a config do usuário, iniciar com o Windows | — |

Os núcleos de telas e áudio ficam atrás de interfaces próprias, para permitir TDD sem hardware real.

Decisões: [decisions/](decisions/). Comportamento visível ao usuário: [../usage/README.md](../usage/README.md).

## Núcleo de telas

- `IDisplayApi`: fronteira fina com o Windows (`QueryAll`, `Activate`, `Deactivate`, `SetPrimary`). Implementação real: `Ccd/CcdDisplayApi` (P/Invoke de `QueryDisplayConfig` / `SetDisplayConfig`); nos testes, `FakeDisplayApi`.
- `DisplayService`: toda a lógica (idempotência, não desativar a última tela ativa, passar a principal adiante antes de desativá-la, só tela ativa pode ser principal, telas virtuais ocultas por padrão em `List`).
- `VirtualDisplayDetector`: heurística por caminho do dispositivo/nome (Parsec `PSCCDD`, Virtual Desktop `VDD`).
- Identificador da tela: caminho do dispositivo do monitor (estável entre execuções).
- Ativar, desativar e definir principal enviam a configuração atual (caminhos e modos) ajustada com `SDC_USE_SUPPLIED_DISPLAY_CONFIG`, validada antes (`SDC_VALIDATE`). Na ativação, a tela nova entra sem modo e o Windows escolhe resolução e posição. Testado na máquina real; `SDC_TOPOLOGY_SUPPLIED` e `SDC_TOPOLOGY_EXTEND` não funcionaram (erro 87 / sem efeito).
- Posição ao ativar: o Windows põe a tela nova à direita; `CcdDisplayApi.Activate` a move em seguida para a esquerda de todas as ativas, com o topo na origem da principal (cálculo puro em `DisplayLayout.PlaceLeftOfAll`, testado). Reflete o layout físico do usuário (TV na ponta esquerda).
- `tools/CouchMode.DisplayProbe`: console para teste manual (`list` é só leitura; os demais pedem confirmação).

## Núcleo de áudio

- `IAudioApi`: fronteira fina (`QueryRenderDevices`, `SetDefault(id, role)`). Implementação real: `Audio/Com/CoreAudioApi` (COM direto: `IMMDeviceEnumerator` para listar e `IPolicyConfig`, não documentada, para trocar o padrão; ver [ADR 0005](decisions/0005-audio-com-direto.md)); nos testes, `FakeAudioApi`.
- `AudioService`: `List` (oculta virtuais e não ativas por padrão), `Find` (qualquer estado; a etapa de modos espera a saída da TV virar `Active`), `GetDefaults`, `SetDefault(id, includeCommunications=false)` (só saída `Active`; idempotente; devolve os padrões anteriores) e `Restore(AudioDefaults)` (ignora, sem lançar, saída que sumiu).
- Estados: `Active`, `Disabled`, `NotPresent`, `Unplugged`. `Media` = papéis Console + Multimedia; `Communications` é separado.
- O núcleo **não guarda** a saída anterior: devolve `AudioDefaults` e quem chama (modos) guarda e entrega de volta.
- `VirtualAudioDetector`: heurística por nome (Steam Streaming, Virtual, Parsec, VB-Audio, Voicemeeter, CABLE, Remote Audio).
- Saídas fantasma (`NotPresent`) acumulam no Windows; a camada de cima só mostra as `Active`.
- `tools/CouchMode.AudioProbe`: console para teste manual (`list` é só leitura; `set`/`restore` pedem confirmação).

## Modos

- `Mode`: `Id`, `Name`, regras por tela (`DisplayRule`: `DisplayId` + `DisplayName` + `Keep|On|Off`), tela principal opcional e `AudioTarget` (`Keep` | `Previous` | `Device`, com `FallbackDeviceId`). Lista aberta de modos; hoje TV e Normal.
- `ModeOptions` (globais, não por modo): `ChangeCommunications` (desligado por padrão), `WaitTimeout` (30 s) e `WaitInterval` (500 ms).
- `ModeService.ApplyAsync(mode, ct, progress)` → `ModeResult` (`Applied`, `AlreadyApplied`, `WaitingTimedOut`, `Cancelled`, `Error` + `Reason` + mensagem + passos). Ordem: valida as telas (Id, senão nome único) antes de mexer → ligar, principal, desligar → áudio. `Device` (saída achada por Id, senão pelo nome exato, senão pelo nome seguido de " (" — o Windows chama a saída da TV de "Panasonic-TV (NVIDIA High Definition Audio)"): lembra o áudio atual (se ainda não há lembrado), espera a saída ficar `Active` (`AudioService.Find` + `IDelay`, sem travar a thread de interface) e troca. `Previous`: `Restore` do lembrado, senão `FallbackDeviceId`, senão não mexe e avisa (`NoAudioToRestore`).
- Sem rollback: falha no meio devolve o que já foi feito; timeout do áudio mantém a tela ligada e o estado lembrado ([ADR 0006](decisions/0006-modos-estado-e-falhas.md)).
- Persistência (`%AppData%`, ADR 0003): `ModeSettingsStore` (`config.json`, modos e opções) e `ModeStateStore` (`state.json`, modo ativo e áudio lembrado). Arquivo ausente ou corrompido = padrão. Formato em [guides/configuration.md](../guides/configuration.md).
- `tools/CouchMode.ModeProbe`: `list` é só leitura; `run` pede confirmação, aplica TV e Normal e devolve tudo ao original.

## Bandeja e painel (WPF)

Projeto `src/CouchMode.App` (`net9.0-windows`, executável `CouchMode.exe`). Decisões: [ADR 0007](decisions/0007-bandeja-h-notifyicon.md). Telas aprovadas: [design](../design/README.md).

- **Lógica testável (`tests/CouchMode.App.Tests`):**
  - `ViewModels/PanelViewModel`: listas de modos, telas e saídas; liga/desliga tela (a principal e telas indisponíveis ficam bloqueadas); troca de saída; `ApplyModeAsync` com estados `Idle` → `Applying` → `WaitingAudio` → `Error`; `RetryAsync`/`DismissError`; evento `ModeApplied`. `RefreshAsync` não reconstrói a lista se nada mudou.
  - `Services/FirstRunModes`: sem modos no `config.json`, cria Modo TV e Modo normal se existir exatamente uma tela real desativada (a TV); senão o painel mostra "Nenhum modo configurado".
  - `Services/NotificationMessages`: converte `ModeResult` em título e texto (quadro 5b).
  - `Services/TrayPlacement`: posição do painel junto da barra de tarefas em qualquer borda; `Services/ThemeService`: decisão claro/escuro (`AppsUseLightTheme`).
- **Sem teste automático (conferido rodando o app):** XAML (`Views/`, `Themes/`, `Controls/Glyph`), `TrayController` (ícone, menu, balão), `SingleInstance` (Mutex + evento nomeado; a segunda execução abre o painel da primeira), P/Invoke de monitor/DPI (`NativeMethods`).
- **Tema:** `Themes/Light.xaml` e `Dark.xaml` (cores do design) trocados em `Application.Resources.MergedDictionaries[1]` ao mudar o tema do Windows. `--theme=light|dark` força o tema (para conferir o visual).
- **Atualização do painel:** ao abrir, após cada ação, em `SystemEvents.DisplaySettingsChanged` e a cada 2 s com o painel aberto. O painel fecha ao perder o foco ou com Esc.
- **Iniciar com o Windows:** `Services/StartupService` (testado) sobre `IStartupRegistry` (`WindowsStartupRegistry`); ver [ADR 0009](decisions/0009-iniciar-com-windows.md).
- **Janela de configurações (`Views/SettingsWindow`):** páginas Modos e Configurações. `ViewModels/SettingsViewModel` grava cada chave na hora; `ViewModels/ModeEditorViewModel` (com `ModeDraft`/`DisplayRow`) edita os modos e só grava ao Salvar. Ao gravar, `PanelViewModel.ApplySettingsAsync` atualiza painel e `ModeService.Options` sem reiniciar. `--settings[=modes]` abre a janela ao iniciar (conferência visual).
