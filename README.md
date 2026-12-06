# CouchMode

App de bandeja para Windows 11 que, com um clique, ativa ou desativa telas e troca a saída de áudio padrão.

![Painel do CouchMode](docs/images/panel.png)

## O problema

Ao ligar a TV como terceira tela, é preciso abrir a configuração de telas e depois a de áudio para trocar a saída. Ao desligar a TV, tudo se repete ao contrário. O CouchMode reduz isso a um clique.

## O que faz

- **Modo TV:** liga a TV, espera a saída de áudio dela aparecer e passa o som para ela.
- **Modo normal:** desliga a TV e volta o som para a saída que estava em uso.
- Os dois modos são editáveis: o que cada tela faz, qual é a principal e qual saída de áudio usar.
- Painel para ligar telas e trocar o som avulso, menu no ícone da bandeja, tema claro e escuro.
- Opções: iniciar com o Windows, trocar também a saída de comunicação, mostrar dispositivos virtuais, aviso ao trocar de modo.

![Edição dos modos](docs/images/modes.png)

![Configurações no tema escuro](docs/images/settings.png)

## Baixar e usar

1. Baixe `CouchMode-v1.0.1-win-x64.exe` em [Releases](https://github.com/BrennerFSouza/CouchMode/releases).
2. Coloque o arquivo numa pasta fixa e abra. Não há instalador nem precisa de administrador.
3. O ícone fica na bandeja (talvez na área oculta, junto do `^`). Clique para abrir o painel.

Na primeira execução, se exatamente uma tela estiver desativada (a TV), os dois modos são criados sozinhos. Caso contrário, configure-os na engrenagem, em **Modos**.

**Aviso do SmartScreen:** o `.exe` não é assinado digitalmente, então o Windows pode mostrar "O Windows protegeu o computador". Clique em **Mais informações → Executar assim mesmo**. Para conferir o arquivo, compare o hash com o `.sha256` da release:

```powershell
Get-FileHash .\CouchMode-v1.0.1-win-x64.exe -Algorithm SHA256
```

## Requisitos

Windows 11 de 64 bits. O .NET já vem dentro do `.exe`.

## Limitações conhecidas

- A troca da saída de áudio usa `IPolicyConfig`, uma interface **não documentada** do Windows (a mesma de ferramentas conhecidas). Uma atualização do Windows pode quebrá-la ([ADR 0005](docs/architecture/decisions/0005-audio-com-direto.md)).
- A TV ligada pelo app é estendida e posicionada à esquerda das outras telas; não há duplicação de tela.
- São dois modos fixos e o uso é manual: o app não detecta a TV sozinho.
- A interface é só em português.
- Definir a tela principal e a detecção de telas virtuais (Parsec, Virtual Desktop) foram pouco testadas em hardware real.

## Desenvolvimento

C# / .NET 9 com WPF. Índice da documentação em [docs/README.md](docs/README.md):

- [Guias](docs/guides/) (setup, build/release, configuração)
- [Arquitetura](docs/architecture/overview.md) e [decisões](docs/architecture/decisions/)
- [Manual de uso](docs/usage/README.md)
- [Design](docs/design/README.md)
- [Planejamento](planning/backlog.md)

## Licença

[MIT](LICENSE). Componentes de terceiros: [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
