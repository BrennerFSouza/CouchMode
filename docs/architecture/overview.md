# Arquitetura — visão geral

> Mapa dos módulos; os núcleos de telas (etapa 3) e de áudio (etapa 4) já existem, os demais são previstos.

| Módulo | Responsabilidade | Depende de |
|---|---|---|
| Núcleo de telas (`src/ScreenSound.Core/Displays`) | Listar telas (inclusive desativadas), ativar, desativar e definir a principal; marca telas virtuais | API CCD do Windows |
| Núcleo de áudio | Listar saídas, trocar o padrão de mídia (e, opcionalmente, o de comunicação), lembrar a saída anterior; oculta dispositivos virtuais por padrão | API do Windows |
| Modos | Aplicar Modo TV / Normal: ativa a tela, espera a saída de áudio da TV aparecer, troca o áudio; ao sair do Modo TV, restaura o anterior | Núcleo de telas, núcleo de áudio, configurações |
| Bandeja e painel (WPF) | Ícone, menu do botão direito, painel por duplo clique, notificações | Modos, configurações |
| Configurações | Ler/gravar a config do usuário, iniciar com o Windows | — |

Os núcleos de telas e áudio ficam atrás de interfaces próprias, para permitir TDD sem hardware real.

Decisões: [decisions/](decisions/). Comportamento visível ao usuário: [../usage/README.md](../usage/README.md).

## Núcleo de telas

- `IDisplayApi`: fronteira fina com o Windows (`QueryAll`, `Activate`, `Deactivate`, `SetPrimary`). Implementação real: `Ccd/CcdDisplayApi` (P/Invoke de `QueryDisplayConfig` / `SetDisplayConfig`); nos testes, `FakeDisplayApi`.
- `DisplayService`: toda a lógica (idempotência, não desativar a última tela ativa, passar a principal adiante antes de desativá-la, só tela ativa pode ser principal, telas virtuais ocultas por padrão em `List`).
- `VirtualDisplayDetector`: heurística por caminho do dispositivo/nome (Parsec `PSCCDD`, Virtual Desktop `VDD`).
- Identificador da tela: caminho do dispositivo do monitor (estável entre execuções).
- Ativar, desativar e definir principal enviam a configuração atual (caminhos e modos) ajustada com `SDC_USE_SUPPLIED_DISPLAY_CONFIG`, validada antes (`SDC_VALIDATE`). Na ativação, a tela nova entra sem modo e o Windows escolhe resolução e posição. Testado na máquina real; `SDC_TOPOLOGY_SUPPLIED` e `SDC_TOPOLOGY_EXTEND` não funcionaram (erro 87 / sem efeito).
- `tools/ScreenSound.DisplayProbe`: console para teste manual (`list` é só leitura; os demais pedem confirmação).

## Núcleo de áudio

- `IAudioApi`: fronteira fina (`QueryRenderDevices`, `SetDefault(id, role)`). Implementação real: `Audio/Com/CoreAudioApi` (COM direto: `IMMDeviceEnumerator` para listar e `IPolicyConfig`, não documentada, para trocar o padrão; ver [ADR 0005](decisions/0005-audio-com-direto.md)); nos testes, `FakeAudioApi`.
- `AudioService`: `List` (oculta virtuais e não ativas por padrão), `Find` (qualquer estado; a etapa de modos espera a saída da TV virar `Active`), `GetDefaults`, `SetDefault(id, includeCommunications=false)` (só saída `Active`; idempotente; devolve os padrões anteriores) e `Restore(AudioDefaults)` (ignora, sem lançar, saída que sumiu).
- Estados: `Active`, `Disabled`, `NotPresent`, `Unplugged`. `Media` = papéis Console + Multimedia; `Communications` é separado.
- O núcleo **não guarda** a saída anterior: devolve `AudioDefaults` e quem chama (modos) guarda e entrega de volta.
- `VirtualAudioDetector`: heurística por nome (Steam Streaming, Virtual, Parsec, VB-Audio, Voicemeeter, CABLE, Remote Audio).
- Saídas fantasma (`NotPresent`) acumulam no Windows; a camada de cima só mostra as `Active`.
- `tools/ScreenSound.AudioProbe`: console para teste manual (`list` é só leitura; `set`/`restore` pedem confirmação).
