# 0008 — Nome final CouchMode, com migração da config

**Status:** aceita

**Decisão:** o app se chama CouchMode em tudo (interface, `.exe`, projetos, namespaces, `%AppData%\CouchMode`), como o repositório. O nome de trabalho era ScreenSound.

**Por quê:** um nome só antes da primeira release; depois dela a troca custaria mais.

**Consequências:** na abertura, se `%AppData%\CouchMode` não existe e `%AppData%\ScreenSound` existe, `config.json` e `state.json` são copiados; a pasta antiga fica intacta e pode ser apagada à mão.
