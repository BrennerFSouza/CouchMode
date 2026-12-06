# 0005 — Áudio via COM direto, sem biblioteca NuGet

**Status:** aceita

**Decisão:** listar saídas com `IMMDeviceEnumerator` e trocar o padrão com `IPolicyConfig`, ambos por `ComImport`, sem pacote NuGet.

**Por quê:** nenhuma biblioteca mantida e compatível com MIT troca o padrão (NAudio só lista; AudioSwitcher está abandonada). Mesmo estilo do P/Invoke das telas e zero dependência.

**Risco:** `IPolicyConfig` não é documentada; é a mesma usada por NirCmd, SoundSwitch e EarTrumpet há anos, mas um update do Windows 11 pode quebrá-la. A fronteira `IAudioApi` isola a troca para outra implementação.

**Consequências:** a ordem dos métodos nas interfaces COM é o layout da vtable e não pode mudar.
