# 0003 — Configuração em `%AppData%`, fora do repositório

**Status:** aceita

**Decisão:** a config do usuário (modos, preferências, áudio lembrado) é gravada em `%AppData%`, nunca no repositório nem ao lado do `.exe`.

**Por quê:** o repositório será público e não deve conter dados pessoais (nomes de telas e dispositivos); o `.exe` portátil pode estar em pasta sem permissão de escrita.

**Consequências:** o app precisa criar a pasta/arquivo na primeira execução. Formato e local exato: [guides/configuration.md](../../guides/configuration.md).
