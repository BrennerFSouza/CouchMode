# Manual de uso

> Bandeja, painel e menu já funcionam (etapa 6); edição dos modos e configurações chegam na etapa 7. Telas: [design](../design/README.md).

## Modos

- **Modo TV:** ativa a tela da TV e troca a saída de áudio para a TV.
- **Modo Normal:** desativa a TV e restaura a saída de áudio que estava em uso antes do Modo TV.

Ao ativar a tela da TV o app espera a saída de áudio da TV aparecer (até 30 s) antes de trocar o som; se não aparecer, a tela continua ligada e o app avisa. Aplicar o Modo TV de novo não perde o áudio original.

Os modos serão editáveis (quais telas ficam ativas, qual é a principal, qual saída de áudio) na etapa 7. Na primeira execução, se não há modos, o app cria os dois sozinho quando encontra exatamente uma tela desativada (a TV); a saída de áudio é a de mesmo nome da tela. Sem isso, o painel mostra "Nenhum modo configurado".

## Ícone na bandeja

- **Clique ou duplo clique:** abre o painel junto da barra de tarefas (fecha ao clicar fora ou com Esc).
- **Botão direito:** menu com Modo TV, Modo normal (o ativo marcado), Abrir painel, Configurações e Sair.
- Abrir o app de novo (segunda execução) só abre o painel do que já está rodando.
- Ao aplicar um modo, um aviso do Windows diz o que mudou ("Modo TV ativado — Panasonic-TV ligada. O som agora sai por ela.") ou o que deu errado.

## Painel

- **Modos:** dois cartões; o ativo fica destacado. Clicar aplica o modo ("Ativando…").
- **Telas:** liga/desliga cada tela; a principal fica travada. Enquanto a saída de áudio da TV não aparece, a tela mostra "Ativa · aguardando áudio".
- **Saída de áudio:** clicar numa saída a torna o padrão (sem controle de volume). Enquanto espera a saída da TV aparecer, uma faixa avisa; se ela não aparecer a tempo ou a TV não for detectada, um aviso vermelho oferece **Tentar de novo** ou **Dispensar** (a tela continua como está).
- A engrenagem abre a janela de Configurações (casca por enquanto).
- Segue o tema claro/escuro do Windows.

## Configurações

- Saída de áudio de **comunicação** também trocada (opcional, desligada por padrão).
- Dispositivos de áudio virtuais (Parsec, Virtual Desktop, Steam Streaming) ocultos por padrão, com opção de exibi-los.
- Iniciar com o Windows.
- Notificações.

Onde ficam gravadas: [guides/configuration.md](../guides/configuration.md).
