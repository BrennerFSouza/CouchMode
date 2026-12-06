# Setup de desenvolvimento

## Requisitos

- Windows 11 e **.NET 9 SDK** (`winget install Microsoft.DotNet.SDK.9`).
- IDE à escolha (Visual Studio, Rider, VS Code) ou apenas a CLI `dotnet`.

## Comandos

```powershell
dotnet build
dotnet test
dotnet run --project tools/ScreenSound.DisplayProbe -- list
```

## Estrutura

- `src/ScreenSound.Core` — núcleo (telas; áudio virá na etapa 4)
- `tests/ScreenSound.Core.Tests` — xUnit, usa dublê da API do Windows
- `tools/ScreenSound.DisplayProbe` — teste manual com as telas reais

## Teste manual das telas

`list` só lê. `activate|deactivate|primary <id>` **mudam as telas reais** (janelas mudam de lugar); peça o id no `list` e anote o estado original para voltar a ele.
