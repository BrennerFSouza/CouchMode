# 0001 — C# / .NET WPF em vez de Tauri, Electron ou Python

**Status:** aceita

**Decisão:** usar C# com .NET e WPF.

**Por quê:** o app só roda no Windows e depende de APIs nativas (telas e áudio). C# acessa essas APIs diretamente, gera `.exe` único sem runtime de navegador embutido (Electron/Tauri) e sem interpretador (Python), e tem ícone de bandeja e UI nativos.

**Consequências:** só Windows; sem portabilidade para outros sistemas.
