# Manual de uso (previsto)

> Descreve o comportamento planejado; será ajustado conforme as etapas forem entregues. Telas: [design](../design/README.md).

## Modos

- **Modo TV:** ativa a tela da TV e troca a saída de áudio para a TV.
- **Modo Normal:** desativa a TV e restaura a saída de áudio que estava em uso antes do Modo TV.

Ao ativar a tela da TV o app espera a saída de áudio da TV aparecer (até 30 s) antes de trocar o som; se não aparecer, a tela continua ligada e o app avisa. Aplicar o Modo TV de novo não perde o áudio original.

Os modos são editáveis (quais telas ficam ativas, qual é a principal, qual saída de áudio).

## Ícone na bandeja

- **Clique:** alterna entre os modos.
- **Duplo clique:** abre o painel.
- **Botão direito:** menu com atalhos (aplicar cada modo, abrir painel, configurações, sair).

## Painel

Mostra o modo atual, as telas, a saída de áudio e permite aplicar ou editar os modos.

## Configurações

- Saída de áudio de **comunicação** também trocada (opcional, desligada por padrão).
- Dispositivos de áudio virtuais (Parsec, Virtual Desktop, Steam Streaming) ocultos por padrão, com opção de exibi-los.
- Iniciar com o Windows.
- Notificações.

Onde ficam gravadas: [guides/configuration.md](../guides/configuration.md).
