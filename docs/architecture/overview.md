# Arquitetura — visão geral

> Mapa dos módulos **previstos**; será atualizado conforme cada etapa for implementada.

| Módulo | Responsabilidade | Depende de |
|---|---|---|
| Núcleo de telas | Listar telas, ativar, desativar e definir a principal | API do Windows |
| Núcleo de áudio | Listar saídas, trocar o padrão de mídia (e, opcionalmente, o de comunicação), lembrar a saída anterior; oculta dispositivos virtuais por padrão | API do Windows |
| Modos | Aplicar Modo TV / Normal: ativa a tela, espera a saída de áudio da TV aparecer, troca o áudio; ao sair do Modo TV, restaura o anterior | Núcleo de telas, núcleo de áudio, configurações |
| Bandeja e painel (WPF) | Ícone, menu do botão direito, painel por duplo clique, notificações | Modos, configurações |
| Configurações | Ler/gravar a config do usuário, iniciar com o Windows | — |

Os núcleos de telas e áudio ficam atrás de interfaces próprias, para permitir TDD sem hardware real.

Decisões: [decisions/](decisions/). Comportamento visível ao usuário: [../usage/README.md](../usage/README.md).
