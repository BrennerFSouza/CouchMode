# Setup de desenvolvimento

## Requisitos

- Windows 11 e **.NET 9 SDK** (`winget install Microsoft.DotNet.SDK.9`).
- IDE à escolha (Visual Studio, Rider, VS Code) ou apenas a CLI `dotnet`.

## Comandos

```powershell
dotnet build
dotnet test
dotnet run --project tools/ScreenSound.DisplayProbe -- list
dotnet run --project tools/ScreenSound.AudioProbe -- list
```

## Estrutura

- `src/ScreenSound.Core` — núcleo (telas e áudio)
- `tests/ScreenSound.Core.Tests` — xUnit, usa dublê da API do Windows
- `tools/ScreenSound.DisplayProbe` — teste manual com as telas reais
- `tools/ScreenSound.AudioProbe` — teste manual com as saídas de áudio reais

## Teste manual das telas

`list` só lê. `activate|deactivate|primary <id>` **mudam as telas reais** (janelas mudam de lugar); peça o id no `list` e anote o estado original para voltar a ele.

## Teste manual do áudio

`list` só lê (mostra estado, padrões e virtuais). `set <id|trecho> [--comm]` e `restore <idMídia> [idComunicação]` **mudam a saída de áudio real na hora**; o `set` imprime os padrões anteriores para você restaurar. O trecho do nome só considera saídas ativas.
