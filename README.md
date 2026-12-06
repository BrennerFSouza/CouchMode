# ScreenSound

App de bandeja para Windows 11 que, com um clique, ativa ou desativa telas e troca a saída de áudio padrão.

> **Estado do projeto:** em desenvolvimento. Núcleos de telas (etapa 3), de áudio (etapa 4) e modos (etapa 5) prontos; veja [planning/backlog.md](planning/backlog.md).

## O problema

Ao ligar a TV como terceira tela, é preciso abrir a configuração de telas e depois a de áudio para trocar a saída. Ao desligar a TV, tudo se repete ao contrário. O ScreenSound reduz isso a um clique.

## Como funciona (previsto)

- Dois modos: **Modo TV** e **Modo Normal**.
- O ícone na bandeja aplica o modo; duplo clique abre o painel; o botão direito abre um menu de atalhos.
- Ao sair do Modo TV, a saída de áudio anterior é restaurada.

Detalhes funcionais em [docs/usage/](docs/usage/README.md).

## Stack

C# / .NET com WPF, Windows 11. Distribuição como `.exe` portátil (sem instalador na v1). Motivos em [docs/architecture/decisions/](docs/architecture/decisions/).

## Documentação

Índice completo em [docs/README.md](docs/README.md). Atalhos:

- [Guias](docs/guides/) — setup, build/release, configuração
- [Arquitetura](docs/architecture/overview.md) e [decisões](docs/architecture/decisions/)
- [Manual de uso](docs/usage/README.md)
- [Design](docs/design/README.md)
- [Planejamento](planning/backlog.md)

## Licença

[MIT](LICENSE)
