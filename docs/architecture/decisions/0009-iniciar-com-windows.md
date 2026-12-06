# 0009 — Iniciar com o Windows pela chave Run do usuário

**Status:** aceita

**Decisão:** ligar a opção grava o caminho do `.exe` em `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, valor `CouchMode`. Começa desligada. A opção não vai para o `config.json`: o registro é a fonte da verdade.

**Por quê:** não exige administrador, aparece em "Aplicativos de inicialização" do Windows e é simples de testar. Um atalho na pasta Inicializar exigiria COM só para criá-lo.

**Consequências:**
- Se o item for desativado no Gerenciador de Tarefas (`StartupApproved`), a chave aparece desligada; ligar de novo remove o bloqueio.
- Como o `.exe` é portátil, na abertura o app corrige o caminho registrado quando o arquivo antigo não existe mais.
- Apagar o `.exe` sem desligar a opção deixa um valor órfão, inofensivo.
