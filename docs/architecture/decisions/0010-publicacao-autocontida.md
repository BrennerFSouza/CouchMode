# 0010 — `.exe` autocontido em arquivo único

**Status:** aceita (detalha o [ADR 0004](0004-exe-portatil-v1.md))

**Decisão:** publicar `win-x64` autocontido, em arquivo único comprimido (cerca de 60 MB).

**Por quê:** quem baixa só precisa abrir o arquivo. A alternativa dependente do .NET teria poucos MB, mas exigiria instalar o .NET 9 Desktop Runtime.

**Consequências:** download maior; correções de segurança do .NET só chegam com uma nova release; as bibliotecas nativas são extraídas para uma pasta temporária na primeira execução. Sem trimming (não suportado em WPF).
