<div align="center">

# Component Gallery

**Um componente, quatro jeitos.**

Uma vitrine de componentes .NET MAUI que funcionam, com os níveis lado a lado e o código para copiar.

[![CI](https://github.com/Azincourt-tech/ComponentVault/actions/workflows/ci.yml/badge.svg?branch=develop)](https://github.com/Azincourt-tech/ComponentVault/actions/workflows/ci.yml)
[![.NET](https://img.shields.io/badge/.NET-10-E85D04?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![.NET MAUI](https://img.shields.io/badge/.NET%20MAUI-10.0.130-DC2F02)](https://learn.microsoft.com/dotnet/maui/)
[![C#](https://img.shields.io/badge/C%23-latest-9D0208?logo=csharp&logoColor=white)](https://learn.microsoft.com/dotnet/csharp/)
[![Plataformas](https://img.shields.io/badge/plataformas-Android%20%7C%20Windows-370617)](#começando)
[![Licença](https://img.shields.io/badge/licen%C3%A7a-MIT-03071E)](LICENSE)

![Componentes](https://img.shields.io/badge/componentes-56-F48C06)
![Variantes](https://img.shields.io/badge/variantes-210-FAA307)
![Temas](https://img.shields.io/badge/temas-Claro%20%C2%B7%20Escuro%20%C2%B7%20Vidro-FFBA08)
![Testes](https://img.shields.io/badge/testes-xUnit%20v3-6A040F)

[Níveis](#os-quatro-níveis) ·
[Catálogo](#catálogo) ·
[Design system](#design-system) ·
[Bibliotecas](#bibliotecas) ·
[Arquitetura](#arquitetura) ·
[Começando](#começando) ·
[Roadmap](ROADMAP.md)

<img src="docs/img/janela-escuro.jpg" alt="Catálogo no Windows, no tema Escuro" width="100%">

<img src="docs/img/celular-claro.jpg" alt="Início no Android, tema Claro" width="32%"> <img src="docs/img/celular-escuro.jpg" alt="Início no Android, tema Escuro" width="32%"> <img src="docs/img/celular-vidro.jpg" alt="Início no Android, tema Vidro" width="32%">

</div>

---

## Sobre

O Component Gallery mostra, para cada componente de interface, **até onde dá para levar o .NET MAUI**. Cada exemplo é código de verdade, rodando no app, e o trecho que se copia é extraído do próprio código-fonte. Por isso, ele nunca diverge do que está na tela.

Cada componente tem quatro abas:

| Aba | O que tem |
|---|---|
| **Preview** | O componente funcionando, para tocar, digitar e arrastar, com as decisões de design e usabilidade. |
| **Lado a lado** | Todos os níveis juntos, para comparar de relance. |
| **Docs** | Quando usar, limitações e as propriedades principais. |
| **Código** | O XAML e o C# com realce de sintaxe, para copiar ou mandar como arquivo. |

No Windows, um menu lateral fica sempre à mão: só com os ícones ou expandido, com a lista de todos os componentes. **Ctrl F** busca, **Alt ←** ou o botão de voltar do mouse voltam, e **Esc** fecha o que abre em tela cheia.

O modo **Apresentar** mostra o componente em tela cheia, e dá para trocar de nível com as setas do teclado ou deslizando o dedo.

A estrela guarda os **favoritos**, que têm filtro próprio no Catálogo, e a tela Início mostra os **vistos por último**, cada um no nível em que você parou. Tudo fica só no aparelho.

Uma vez por dia, o app pergunta ao GitHub se há uma **versão nova**. Se houver, ele avisa no Início, e a tela Sobre mostra o que mudou. No Android, ela também baixa, confere e abre a instalação; no Windows, leva à página do Release. Dá para desligar a consulta.

> O repositório, os projetos e o identificador do app mantêm o nome antigo, ComponentVault.

## Os quatro níveis

| | Nível | O que mostra |
|:---:|---|---|
| ![](https://img.shields.io/badge/-%20-8B93A1) | **Base MAUI** | O controle cru, sem nenhum estilo: o que a plataforma entrega. |
| ![](https://img.shields.io/badge/-%20-E85D04) | **Estilizado** | O mesmo controle levado ao limite com os tokens do design system. |
| ![](https://img.shields.io/badge/-%20-14A394) | **Custom** | Desenhado à mão, com Microsoft.Maui.Graphics, SkiaSharp e handlers. |
| ![](https://img.shields.io/badge/-%20-FFBA08) | **Biblioteca** | Feito com bibliotecas livres do ecossistema. Quando mais de uma tem o componente, cada uma ganha a própria aba. |

A cor de cada nível é a mesma em todo o app: no seletor de nível, nos selos, na tela Início e no modo Apresentar.

## Catálogo

| Categoria | Componentes |
|---|---|
| **Ações** | Button, Chips, FAB, Toque |
| **Entradas** | Entry, Editor, SearchBar, Fala para texto, Stepper, Código OTP, Picker, DatePicker, Assinatura, Envio de arquivos, Formulário |
| **Seleção** | Switch, CheckBox, RadioButton, Slider, Segmented control, Rating, Seletor de cor |
| **Feedback** | Progress, Skeleton, Alert, Toast, Empty state, Estados de tela, Tooltip e menu |
| **Exibição** | Badge, Avatar, Ícones, Timeline, Imagem, Galeria, Player de vídeo, Player de áudio, Carrossel de mídia, Visualizador de PDF, Visualizador de documentos, Câmera, Leitor de código, Animação Lottie |
| **Contêineres** | Glass, Card, Expander, List, Carousel, Layouts |
| **Navegação** | Tabs, Popup, Bottom sheet, Menu lateral, Paginação |
| **Dados** | Chart, Tabela |

## Design system

### Temas

Três temas, cada um com o próprio material, trocáveis ao vivo pelo menu:

| Tema | Visual |
|---|---|
| **Claro "Pérola"** | Fundo frio, cards brancos com aresta de aço e uma luz quente e fraca por trás, que dá a pérola. |
| **Escuro "Titânio"** | Cinza de metal, com aresta usinada nos cards e luz de aço atrás do conteúdo. |
| **Vidro** | Superfícies translúcidas sobre luzes vivas, no estilo do Liquid Glass da Apple. |

O fundo é uma **luz animada**: manchas que fluem como líquido, contidas no Claro e no Escuro. No Vidro ela é mais forte e ganha um campo de estrelas, que pisca e gira devagar.

### Paleta "Fiery Red Sunset"

![#03071E](https://img.shields.io/badge/%2303071E-03071E)
![#370617](https://img.shields.io/badge/%23370617-370617)
![#6A040F](https://img.shields.io/badge/%236A040F-6A040F)
![#9D0208](https://img.shields.io/badge/%239D0208-9D0208)
![#D00000](https://img.shields.io/badge/%23D00000-D00000)
![#DC2F02](https://img.shields.io/badge/%23DC2F02-DC2F02)
![#E85D04](https://img.shields.io/badge/%23E85D04-E85D04)
![#F48C06](https://img.shields.io/badge/%23F48C06-F48C06)
![#FAA307](https://img.shields.io/badge/%23FAA307-FAA307)
![#FFBA08](https://img.shields.io/badge/%23FFBA08-FFBA08)

O destaque é o **Cayenne `#E85D04`**, de propósito longe do azul nativo do Windows e do Android, para o nível Estilizado se separar do Base à primeira vista. O texto sobre ele é escuro, com contraste de 5,7:1.

### Princípios

- **Uma cor de destaque**, usada com intenção nos pontos de ação e estado; o resto é neutro.
- **Linhas finas no lugar de sombras**, tinta quase preta e corpo de 16 px.
- **Tipografia:** Plus Jakarta Sans para a interface e JetBrains Mono para código.
- **Movimento curto:** resposta ao toque em 90 ms, transição de página com elemento compartilhado (Hero) e entrada em cascata nas listas.
- **Responsivo pela largura, não pelo aparelho:** três faixas (compacta, média e expandida) que mudam ao vivo quando a janela muda de tamanho.
- **Estilos sempre nomeados**, nunca implícitos, para o nível Base continuar cru.
- **Leitor de tela e teclado:** o que é desenhado à mão diz o nome, o papel e o estado, e aceita passos no lugar do arrasto. Conferido com o TalkBack; no Windows, com o Tab, o Enter e as setas.

As cores trocáveis ficam em três paletas, consumidas por `{DynamicResource}`. Um teste garante que as três têm as mesmas chaves e que toda chave usada no XAML existe.

## Bibliotecas

Só entram bibliotecas **100% livres** (MIT ou equivalente, sem cadastro nem chave) e com build para **.NET 10**.

| Biblioteca | Licença | Usada em |
|---|---|---|
| [Syncfusion Toolkit](https://github.com/syncfusion/maui-toolkit) | MIT | Bottom sheet, Button, Card, Carousel, Chart, Chips, DatePicker, Entry, Expander e Accordion, Formulário, List, Menu lateral, OTP, Picker, Popup, Progress, Segmented, Skeleton, Stepper, Tabs, Toque |
| [UraniumUI](https://github.com/enisn/UraniumUI) | Apache-2.0 | Button, CheckBox, DatePicker, Entry, Estados de tela, Formulário, Layouts, Picker, RadioButton, SearchBar, Tabs, Toque |
| [CommunityToolkit.Maui](https://github.com/CommunityToolkit/Maui) | MIT | Assinatura, Avatar, Estados de tela, Expander, Fala para texto, Formulário (máscaras e regras), Layouts, Popup, Rating, Toast, Toque |
| [CommunityToolkit.Maui.MediaElement](https://github.com/CommunityToolkit/Maui) | MIT | Players de vídeo e áudio |
| [CommunityToolkit.Maui.Camera](https://github.com/CommunityToolkit/Maui) | MIT | Câmera (imagem ao vivo, foto e vídeo) |
| [ZXing.Net](https://github.com/micjahn/ZXing.Net) | Apache-2.0 | Leitor de código (leitura e criação) |
| [ZXing.Net.Maui](https://github.com/Redth/ZXing.Net.Maui) | MIT | Leitor de código (controle pronto) |
| [Sharpnado.Tabs](https://github.com/roubachof/Sharpnado.Tabs) | MIT | Tabs, Segmented |
| [LiveCharts2](https://github.com/beto-rodriguez/LiveCharts2) | MIT | Chart |
| [Microcharts](https://github.com/microcharts-dotnet/Microcharts) | MIT | Chart (minigráficos) |
| [Plugin.Maui.Calendar](https://github.com/yurkinh/Plugin.Maui.Calendar) | MIT | DatePicker (agenda com eventos) |
| [MauiIcons](https://github.com/AathifMahir/MauiIcons) | MIT | Ícones (Fluent) |
| [SkiaSharp](https://github.com/mono/SkiaSharp) | MIT | Desenho dos níveis Custom |
| [SkiaSharp.Skottie](https://github.com/mono/SkiaSharp) | MIT | Animação Lottie |
| [Markdig](https://github.com/xoofx/markdig) | BSD-2-Clause | Visualizador de documentos |
| [PDFsharp](https://github.com/empira/PDFsharp) 6.2.4 | MIT | Visualizador de PDF (cópia com marca d'água). As estáveis da 6.5 em diante são AGPL |
| [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) | MIT | ViewModels, Estados de tela, Formulário (validação e comandos) |

A tela **Sobre** do app lista tudo o que ele leva de terceiros, inclusive o que vem junto com as bibliotecas, as letras, os ícones e o clipe de vídeo, com o texto de cada licença.

> O **Syncfusion Toolkit** tem o código aberto, é separado da linha paga da Syncfusion e não pede chave de licença.

## Arquitetura

```mermaid
flowchart LR
    App["ComponentVault.App<br/><sub>Shell, DI, páginas</sub>"] --> Lib["ComponentVault.Lib<br/><sub>design system, controles, previews</sub>"]
    App --> Core["ComponentVault.Core<br/><sub>modelos, serviços, ViewModels</sub>"]
    Tests["ComponentVault.Tests<br/><sub>xUnit v3</sub>"] --> Core
    Tests -. lê o fonte .-> Lib
```

```
src/
  ComponentVault.Core    net10.0 puro: modelos, serviços, ViewModels (sem MAUI)
  ComponentVault.Lib     design system (tokens, paletas, estilos), controles e previews
  ComponentVault.App     app MAUI: Shell, DI, páginas
tests/
  ComponentVault.Tests   serviços, ViewModels e consistência do catálogo com o código
tools/                   roteiros que fotografam telas no Windows e no Android
docs/                    política de privacidade, notas da loja e as imagens deste README
```

- **Snippets nunca divergem do código.** A Lib embute o próprio fonte como recurso, e o app extrai as regiões marcadas com `<!-- snippet:id -->` / `// snippet:id`.
- **Adicionar um componente** é criar o preview com `[ShowcasePreview("id")]` e uma entrada no `ComponentCatalog`. Um teste falha se um snippet ou preview citado não existir.
- **Core sem MAUI.** O compilador garante que nenhuma ViewModel referencie `Microsoft.Maui.*`, e os testes rodam sem o workload.

## Começando

### Requisitos

- Windows 10 (versão 1809) ou mais novo.
- SDK do **.NET 10** com os workloads do **MAUI**: `dotnet workload install maui-windows maui-android`.
- Para o Android: o Android SDK e um emulador ou aparelho. O Visual Studio, com "Desenvolvimento .NET Multiplataforma", instala tudo; o Rider também abre o projeto.

### Rodar

O trabalho fica na branch `develop`:

```powershell
git clone -b develop https://github.com/Azincourt-tech/ComponentVault.git
```

Testes, que não precisam do MAUI:

```powershell
dotnet test --project tests/ComponentVault.Tests
```

App no Windows:

```powershell
dotnet build src/ComponentVault.App -f net10.0-windows10.0.19041.0 -t:Run
```

App num emulador Android já ligado. O comando instala, e você abre pelo ícone:

```powershell
dotnet build src/ComponentVault.App -f net10.0-android -r android-x64 -t:Install
```

Pelo editor, abra `ComponentVault.slnx` e rode o projeto `ComponentVault.App`. Para continuar o trabalho em outra máquina, siga o passo a passo do [AGENTS.md](AGENTS.md).

### Variáveis de desenvolvimento

Servem para abrir o app direto numa tela e para fazer capturas automatizadas:

| Variável | Efeito |
|---|---|
| `COMPONENTVAULT_START` | Abre numa rota do Shell, ex.: `catalog` ou `catalog/component?id=switch`. Aceita `&variant=switch.styled`, `&present=true` e `&tab=compare\|docs\|code`. |
| `COMPONENTVAULT_THEME` | Força `Light`, `Dark` ou `Glass` nesta execução, sem salvar a preferência. |
| `COMPONENTVAULT_SIZE` | Abre a janela num tamanho, ex.: `390x844`, `768x1024` ou `1280x800`. |
| `COMPONENTVAULT_LINK` | Só no Debug do Windows: um arquivo de texto em que cada `tema\|rota` gravado troca a tela, sem reabrir o app. |

No Windows, uma exceção não tratada é registrada em `%LOCALAPPDATA%\Component Gallery\crash.log`.

## Problemas conhecidos

- **Windows com leitor de tela.** Com MAUI 10.0.130 e Windows App SDK 1.8 (WinUI 3.1.8), qualquer página com `ScrollView` derruba o app (access violation em `Microsoft.UI.Xaml.dll`) quando a UI Automation percorre a árvore, como faz o Narrador. O erro se repete num app MAUI vazio com um `ScrollView` e um `Label`, inclusive com o Windows App SDK self-contained. É um bug do framework, a conferir nas próximas versões do MAUI e do Windows App SDK.
- **Android só no emulador.** O app roda no Android desde 17/12/2026, mas ainda não foi conferido num aparelho físico. Está no [roadmap](ROADMAP.md).

## Decisões (ADRs)

As decisões do PRD valem (CommunityToolkit.Mvvm, Lib separada, SQLite para preferências, favoritos e vistos, Shell e `.resx`), com estes acréscimos:

| ADR | Decisão |
|---|---|
| **006** | **Core sem MAUI.** ViewModels e serviços num projeto `net10.0` puro: o compilador impede referências a `Microsoft.Maui.*` e os testes rodam sem workload. |
| **007** | **Aviso de cópia dentro do app.** No Windows, o Snackbar do CommunityToolkit vira notificação do sistema; o aviso "copiado" é um componente próprio na tela. |

## Contribuindo

Leia o [AGENTS.md](AGENTS.md) antes de mexer no código: ele traz o ambiente, as convenções de commit, o design system e as armadilhas já encontradas. O que falta fazer está no [ROADMAP.md](ROADMAP.md).

## Licença

Distribuído sob a licença [MIT](LICENSE).
