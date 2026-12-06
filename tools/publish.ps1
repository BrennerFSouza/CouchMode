# Gera o .exe portatil e o hash em artifacts/ (docs/guides/build-and-release.md).
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$project = Join-Path $root 'src\CouchMode.App\CouchMode.App.csproj'
$version = ([string]([xml](Get-Content $project -Raw)).Project.PropertyGroup.Version).Trim()
$artifacts = Join-Path $root 'artifacts'
$staging = Join-Path $artifacts 'publish'
$name = "CouchMode-v$version-win-x64.exe"

if (Test-Path $staging) { Remove-Item $staging -Recurse -Force }

# sem simbolos de depuracao: eles levariam caminhos da maquina de build para o .exe publico
dotnet publish $project -c Release -r win-x64 --self-contained -o $staging --nologo `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true `
    -p:DebugType=none -p:DebugSymbols=false -p:SatelliteResourceLanguages=pt-BR
if ($LASTEXITCODE -ne 0) { throw "dotnet publish falhou ($LASTEXITCODE)" }

$exe = Join-Path $artifacts $name
Copy-Item (Join-Path $staging 'CouchMode.exe') $exe -Force
$hash = (Get-FileHash $exe -Algorithm SHA256).Hash.ToLower()
Set-Content "$exe.sha256" "$hash  $name" -Encoding ascii

"{0} ({1:N1} MB)" -f $exe, ((Get-Item $exe).Length / 1MB)
"SHA-256: $hash"
"Arquivos na publicacao: $((Get-ChildItem $staging -File).Name -join ', ')"
