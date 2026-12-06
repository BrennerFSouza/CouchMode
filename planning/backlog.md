# Backlog

Etapas pequenas, uma por vez, validadas antes de avançar. Etapas 1 a 6 concluídas.

3. ~~**Núcleo de telas**~~ — listar, ativar, desativar, definir principal. TDD. Feita; pendente: testar definir principal real e confirmar a detecção de Parsec/Virtual Desktop com eles ligados.
4. ~~**Núcleo de áudio**~~ — listar saídas, trocar o padrão de mídia e, opcionalmente, o de comunicação, devolver a anterior. TDD. Feita; pendente: testar a troca de comunicação real e o surgimento da saída da TV após ativar a tela.
5. **Modos** — aplicar Modo TV / Normal: ativa a tela, espera a saída de áudio da TV aparecer, troca; restaura a anterior ao sair. Feita (62 testes verdes); validada na máquina real com `tools/CouchMode.ModeProbe` (TV surgindo como Active, troca de mídia e comunicação).
6. **Bandeja e painel WPF** — conforme o [design aprovado](../docs/design/README.md). Feita: ícone, painel, menu, estados e aviso (23 testes novos, 85 no total); validada na máquina real (Modo TV e Modo normal pelo painel; o teste achou e corrigiu a busca da saída de áudio por nome parcial no `ModeService`, 64 testes no núcleo).
7. **Configurações e release** — janela de configurações (conteúdo), edição dos modos, iniciar com o Windows, opção de notificações, `.exe` portátil e release no GitHub Releases.
   - 7.0 renomear para CouchMode: feita e validada.
   - 7a janela de configurações e edição dos modos: feita e validada.
   - 7b iniciar com o Windows e notificações: feita e validada.
   - 7c `.exe`, documentação e release: feita; versão 1.0.0 publicada no GitHub Releases.
