# Setup de desenvolvimento

## Requisitos

- Windows 11 e **.NET 9 SDK** (`winget install Microsoft.DotNet.SDK.9`).
- IDE à escolha (Visual Studio, Rider, VS Code) ou apenas a CLI `dotnet`.

## Comandos

```powershell
dotnet build
dotnet test
dotnet run --project tools/CouchMode.DisplayProbe -- list
dotnet run --project tools/CouchMode.AudioProbe -- list
dotnet run --project src/CouchMode.App
dotnet run --project src/CouchMode.App -- --theme=dark   # força o tema (light|dark)
dotnet run --project src/CouchMode.App -- --settings=modes # já abre as configurações
```

## Estrutura

- `src/CouchMode.Core` — núcleo (telas, áudio e modos)
- `src/CouchMode.App` — app WPF de bandeja (`CouchMode.exe`)
- `tests/CouchMode.Core.Tests` — xUnit, usa dublê da API do Windows
- `tests/CouchMode.App.Tests` — xUnit, view models e serviços de UI com dublês
- `tools/CouchMode.DisplayProbe` — teste manual com as telas reais
- `tools/CouchMode.AudioProbe` — teste manual com as saídas de áudio reais

## Teste manual das telas

`list` só lê. `activate|deactivate|primary <id>` **mudam as telas reais** (janelas mudam de lugar); peça o id no `list` e anote o estado original para voltar a ele.

## Teste manual do áudio

`list` só lê (mostra estado, padrões e virtuais). `set <id|trecho> [--comm]` e `restore <idMídia> [idComunicação]` **mudam a saída de áudio real na hora**; o `set` imprime os padrões anteriores para você restaurar. O trecho do nome só considera saídas ativas.

## Rodar o app

`dotnet run --project src/CouchMode.App` abre o ícone na bandeja (pode ficar na área oculta, junto do ícone ^). Só há uma instância: rodar de novo abre o painel da que já existe. Na primeira execução sem modos, o app grava `%AppData%\CouchMode\config.json` com os modos TV e normal (ver [configuration.md](configuration.md)). Aplicar o Modo TV mexe nas telas e no som reais.
