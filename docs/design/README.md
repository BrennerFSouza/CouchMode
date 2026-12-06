# Design

Telas aprovadas no Claude Design (artifact privado, requer acesso da conta do autor):
https://claude.ai/artifact/Qmbkf98RyLP1PcJkTNxfGa

## Telas

- **Painel principal** — modo atual, telas, saída de áudio e ações.
- **Menu da bandeja** — atalhos do botão direito.
- **Edição dos modos** — telas ativas, principal e saída de áudio de cada modo.
- **Configurações** — áudio de comunicação, dispositivos virtuais, iniciar com o Windows, notificações.
- **Estados e notificações** — estados do painel/ícone e avisos exibidos ao aplicar um modo.

Comportamento funcional: [../usage/README.md](../usage/README.md).

## Implementado (etapa 6)

- **Painel principal** (quadro 1) e **Menu da bandeja** (quadro 2): implementados em `src/CouchMode.App`, nos temas claro e escuro.
- **Estados e notificações** (quadros 5a e 5b): espera da saída de áudio, erro "TV não detectada" com Tentar de novo/Dispensar e aviso ao aplicar o modo (balão do Windows).
- Diferenças em relação ao design: o subtítulo das saídas de áudio ("Fone de ouvido", "Áudio do monitor") não existe na API, então só aparece "Saída atual" / "Em uso nas chamadas"; o ícone de cada saída é um palpite pelo nome (TV, fone, alto-falante); o aviso é o balão nativo do Windows, não um cartão próprio.

## Implementado (etapa 7a)

- **Edição dos modos** (quadro 3) e **Configurações** (quadro 4), nos temas claro e escuro.
- Diferenças em relação ao design: sem o selo "Padrão" na aba; "Disposição" é texto fixo "Estender" (a TV entra à esquerda, não à direita); a saída anterior é uma opção dos dois modos; "Iniciar com o Windows" começa desligado.

Os quadros usam o nome de trabalho ScreenSound; o app se chama CouchMode ([ADR 0008](../architecture/decisions/0008-nome-couchmode.md)).
