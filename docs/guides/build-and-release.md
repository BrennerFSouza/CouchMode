# Build e release

## Gerar o `.exe`

```powershell
.\tools\publish.ps1
```

Gera em `artifacts/` (fora do git) o `CouchMode-vX.Y.Z-win-x64.exe` e o `.sha256`. É uma publicação autocontida em arquivo único, comprimida, sem trimming (não suportado em WPF) e sem símbolos de depuração ([ADR 0010](../architecture/decisions/0010-publicacao-autocontida.md)).

## Versão

SemVer. A versão fica só em `<Version>` de `src/CouchMode.App/CouchMode.App.csproj`; o script, o `.exe` e o rodapé das configurações a usam. A tag é `vX.Y.Z`. Ao mudar a versão, atualize o nome do arquivo no `README.md`.

## Antes de publicar

1. `dotnet test` verde e árvore do git limpa.
2. `.\tools\publish.ps1`.
3. Copiar o `.exe` para uma pasta limpa e conferir: ícone na bandeja, painel, configurações, aplicar os dois modos (muda telas e som de verdade).

## Publicar no GitHub

```powershell
git push origin main
git tag v1.0.0
git push origin v1.0.0
gh release create v1.0.0 artifacts\CouchMode-v1.0.0-win-x64.exe artifacts\CouchMode-v1.0.0-win-x64.exe.sha256 --title "CouchMode 1.0.0" --notes-file docs\releases\v1.0.0.md
```
