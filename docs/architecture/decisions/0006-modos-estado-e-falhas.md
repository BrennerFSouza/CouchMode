# 0006 — Modos: estado persistido, sem rollback, identificação por Id + nome

**Status:** aceita

**Decisão:**
- O áudio anterior ao Modo TV fica em `state.json` (`%AppData%`), não só em memória.
- Não há rollback automático: se o áudio da TV não aparece no tempo limite, a tela continua ligada, o áudio original continua lembrado e o resultado é `WaitingTimedOut`; reaplicar é idempotente.
- Telas e saídas de áudio são salvas com Id **e** nome; se o Id não existe mais, usa-se o nome quando ele é único.
- Aplicar o Modo TV de novo não sobrescreve o áudio lembrado (senão "TV" viraria o anterior).
- Comunicação é opção global, não por modo.

**Por quê:** o app de bandeja pode fechar com a TV ligada e ainda assim o Modo normal deve restaurar o som certo; desfazer a tela por um áudio lento faria as telas piscarem; o Id do monitor pode mudar com a porta HDMI.

**Consequências:** o estado pode ficar defasado se o usuário mexer no som manualmente (Restore ignora o que sumiu). Falha no meio de um modo pode deixar estado parcial, descrito no `ModeResult`.
