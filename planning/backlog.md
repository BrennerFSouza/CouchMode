# Backlog

Etapas pequenas, uma por vez, validadas antes de avançar. Etapas 1 (design), 2 (estrutura e docs) e 3 (núcleo de telas, ativar/desativar testados na máquina real) e 4 (núcleo de áudio, listagem e troca real testadas) concluídas.

3. ~~**Núcleo de telas**~~ — listar, ativar, desativar, definir principal. TDD. Feita; pendente: testar definir principal real e confirmar a detecção de Parsec/Virtual Desktop com eles ligados.
4. ~~**Núcleo de áudio**~~ — listar saídas, trocar o padrão de mídia e, opcionalmente, o de comunicação, devolver a anterior. TDD. Feita; pendente: testar a troca de comunicação real e o surgimento da saída da TV após ativar a tela.
5. **Modos** — aplicar Modo TV / Normal: ativa a tela, espera a saída de áudio da TV aparecer, troca; restaura a anterior ao sair.
6. **Bandeja e painel WPF** — conforme o [design aprovado](../docs/design/README.md).
7. **Configurações e release** — configurações, iniciar com o Windows, notificações, `.exe` portátil e release no GitHub Releases.
