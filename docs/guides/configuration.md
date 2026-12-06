# Configuração

> Formato dos arquivos definido na etapa 5; a tela de configurações e o local na UI vêm na etapa 7.

A configuração do usuário fica em `%AppData%`, fora do repositório ([ADR 0003](../architecture/decisions/0003-config-em-appdata.md)). Aqui serão documentados o local exato do arquivo, seu formato e cada opção. As opções do ponto de vista do usuário estão em [usage](../usage/README.md#configurações).

## Arquivos

Ficam em `%AppData%\ScreenSound\` (pasta definida pelo app; as classes recebem o caminho). Arquivo ausente ou corrompido é tratado como padrão.

- `config.json` — `{ Modes: [Mode], Options: { ChangeCommunications, WaitTimeout, WaitInterval } }`. Cada modo: `Id`, `Name`, `Displays` (`DisplayId`, `DisplayName`, `Action`: `Keep|On|Off`), `PrimaryDisplayId`, `Audio` (`Kind`: `Keep|Previous|Device`, `DeviceId`, `DeviceName`, `FallbackDeviceId`). Tempos no formato `hh:mm:ss`.
- `state.json` — `{ ActiveModeId, RememberedAudio: { MediaId, CommunicationsId } }`; escrito pelo app ao aplicar modos.
