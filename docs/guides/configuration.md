# Configuração

> Os arquivos são gravados pelo app; as opções são editadas na janela de configurações.

A configuração do usuário fica em `%AppData%`, fora do repositório ([ADR 0003](../architecture/decisions/0003-config-em-appdata.md)). Aqui serão documentados o local exato do arquivo, seu formato e cada opção. As opções do ponto de vista do usuário estão em [usage](../usage/README.md#configurações).

## Arquivos

Ficam em `%AppData%\CouchMode\` (pasta definida pelo app; as classes recebem o caminho). Arquivo ausente ou corrompido é tratado como padrão.

- `config.json` — `{ Modes: [Mode], Options: { ChangeCommunications, WaitTimeout, WaitInterval, ShowHiddenDevices, Notify } }`. Cada modo: `Id`, `Name`, `Displays` (`DisplayId`, `DisplayName`, `Action`: `Keep|On|Off`), `PrimaryDisplayId`, `Audio` (`Kind`: `Keep|Previous|Device`, `DeviceId`, `DeviceName`, `FallbackDeviceId`). Tempos no formato `hh:mm:ss`.
- `state.json` — `{ ActiveModeId, RememberedAudio: { MediaId, CommunicationsId } }`; escrito pelo app ao aplicar modos.

Na primeira execução do app, se `config.json` não tem modos, o app os cria quando existe exatamente uma tela real desativada (a TV) e grava o arquivo; o áudio do Modo TV é a saída de mesmo nome da tela (`DeviceName`, sem `DeviceId`). Sem esse caso, nada é gravado e o painel mostra "Nenhum modo configurado".

Se existir a pasta antiga `%AppData%\ScreenSound` e ainda não a nova, os dois arquivos são copiados na abertura ([ADR 0008](../architecture/decisions/0008-nome-couchmode.md)).
