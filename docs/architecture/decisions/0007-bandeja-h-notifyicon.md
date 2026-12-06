# 0007 — Bandeja com H.NotifyIcon.Wpf; menu e painel próprios em WPF

**Status:** aceita

**Decisão:**
- Ícone da bandeja com o pacote NuGet `H.NotifyIcon.Wpf` (licença MIT, mantido), com versão fixa no `.csproj`.
- Menu do botão direito e painel são janelas/estilos WPF próprios (cantos arredondados, tema claro/escuro), não o menu nativo do WinForms.
- Aviso ao trocar de modo: balão do próprio ícone (o Windows 11 o exibe como notificação nativa), sem registro de AUMID nem pacote MSIX.
- Clique simples ou duplo no ícone abre o painel; o menu aplica os modos. Não há "clique alterna os modos" (conflita com o duplo clique e é arriscado: aplicar o Modo TV mexe nas telas e no som).

**Alternativas descartadas:** `NotifyIcon` do WinForms (sem dependência, mas o menu não segue o visual do design); `Hardcodet.NotifyIcon.Wpf` (licença CPOL, sem manutenção); toast via API de notificações (exige identidade de app, complica o `.exe` portátil — [ADR 0004](0004-exe-portatil-v1.md)).

**Consequências:** uma dependência de terceiros; o balão não tem botões, então "Tentar de novo" fica no painel. A posição do painel usa a posição do cursor no clique (o retângulo exato do ícone não é exposto pela biblioteca).
