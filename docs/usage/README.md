# Manual de uso

> Bandeja, painel e menu já funcionam (etapa 6); edição dos modos e configurações também. Telas: [design](../design/README.md).

## Modos

- **Modo TV:** ativa a tela da TV e troca a saída de áudio para a TV.
- **Modo Normal:** desativa a TV e restaura a saída de áudio que estava em uso antes do Modo TV.

Ao ativar a tela da TV o app espera a saída de áudio da TV aparecer (até 30 s) antes de trocar o som; se não aparecer, a tela continua ligada e o app avisa. Aplicar o Modo TV de novo não perde o áudio original.

Na primeira execução, se não há modos, o app cria os dois sozinho quando encontra exatamente uma tela desativada (a TV); a saída de áudio é a de mesmo nome da tela. Sem isso, o painel mostra "Nenhum modo configurado".

## Ícone na bandeja

- **Clique ou duplo clique:** abre o painel junto da barra de tarefas (fecha ao clicar fora ou com Esc).
- **Botão direito:** menu com Modo TV, Modo normal (o ativo marcado), Abrir painel, Configurações e Sair.
- Abrir o app de novo (segunda execução) só abre o painel do que já está rodando.
- Ao aplicar um modo, um aviso do Windows diz o que mudou ("Modo TV ativado — Panasonic-TV ligada. O som agora sai por ela.") ou o que deu errado.

## Painel

- **Modos:** dois cartões; o ativo fica destacado. Clicar aplica o modo ("Ativando…").
- **Telas:** liga/desliga cada tela; a principal fica travada. Enquanto a saída de áudio da TV não aparece, a tela mostra "Ativa · aguardando áudio".
- **Saída de áudio:** clicar numa saída a torna o padrão (sem controle de volume). Enquanto espera a saída da TV aparecer, uma faixa avisa; se ela não aparecer a tempo ou a TV não for detectada, um aviso vermelho oferece **Tentar de novo** ou **Dispensar** (a tela continua como está).
- A engrenagem abre a janela de Configurações.
- Segue o tema claro/escuro do Windows.

## Edição dos modos

Em **Configurações → Modos**, cada modo tem sua aba:

- Para cada tela: **Manter**, **Ligada** ou **Desligada**. Um modo não pode desligar todas.
- **Tela principal:** manter a atual ou uma das telas que não são desligadas.
- **Disposição:** sempre estender (a TV entra à esquerda).
- **Saída de áudio:** a anterior (a que estava em uso antes do Modo TV), uma saída específica ou não mexer. Na aba da TV, "Ao sair do Modo TV" é o áudio do Modo normal.
- Nada vale até clicar em **Salvar**. **Restaurar padrão** recarrega na tela a regra de fábrica do modo.

## Configurações

As chaves valem na hora.

- Saída de áudio de **comunicação** também trocada (opcional, desligada por padrão).
- Dispositivos de áudio virtuais (Parsec, Virtual Desktop, Steam Streaming) ocultos por padrão, com opção de exibi-los.
- Iniciar com o Windows (desligado até você ligar). Se mover o `.exe`, abra-o uma vez para o Windows achar o novo lugar.
- Aviso ao trocar de modo (ligado); desligado, só os erros são avisados.

Onde ficam gravadas: [guides/configuration.md](../guides/configuration.md).
