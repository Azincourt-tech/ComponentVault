using ComponentVault.Core.Models;

namespace ComponentVault.Core.Services.Metadata;

internal static partial class ComponentCatalog
{
    private static IEnumerable<ComponentItem> Containers() =>
    [
        new()
        {
            Id = "glass",
            Name = "Glass",
            Icon = "Sparkle24",
            Category = ComponentCategory.Containers,
            Summary = "Superfícies de vidro translúcido sobre luz difusa, no estilo Liquid Glass.",
            Tags = ["vidro", "liquid glass", "translúcido", "blur", "apple", "tema"],
            AddedOn = new DateOnly(2026, 11, 25),
            Docs = new ComponentDocs
            {
                Overview = "O MAUI não tem desfoque de fundo multiplataforma. O efeito de vidro sai de três camadas: uma luz atrás (degradês radiais), uma superfície branca translúcida e uma aresta com brilho no topo. O tema Vidro do app usa a mesma técnica, com vidro fumê: um azul-noite translúcido, que escurece a luz atrás do texto.",
                Properties =
                [
                    new("BackgroundColor (#2EFFFFFF)", "Branco com cerca de 18% de opacidade: deixa passar a cor de trás."),
                    new("Stroke (LinearGradientBrush)", "Aresta clara em cima, quase invisível embaixo: simula a luz batendo no vidro."),
                    new("Shadow", "Sombra larga e difusa para descolar o painel do fundo."),
                    new("RadialGradientBrush", "Manchas de luz que dão contraste e profundidade ao vidro."),
                ],
                UseCases =
                [
                    "Camadas que flutuam sobre cores e imagens: players, barras de ferramentas, cards de destaque.",
                    "Temas de marca onde a interface deve parecer leve e luminosa.",
                ],
                Limitations =
                [
                    "Sem desfoque real, o vidro depende de um fundo suave; sobre texto ou imagem detalhada, fica difícil ler.",
                    "Texto sobre vidro precisa de contraste alto (branco sobre fundo escuro).",
                ],
            },
            Variants =
            [
                new()
                {
                    Id = "glass.base",
                    Title = "Base MAUI",
                    Tier = VariantTier.Base,
                    Origin = ComponentOrigin.Native,
                    Summary = "Border com fundo translúcido, sem cena atrás e sem aresta de luz: um cinza lavado.",
                    Highlights =
                    [
                        "Só transparência não faz vidro; no tema Claro o painel quase some.",
                        "O MAUI não tem desfoque de fundo multiplataforma.",
                    ],
                    Snippets = [Xaml("Uso", "glass.base")],
                },
                new()
                {
                    Id = "glass.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "Cards do design system só com tokens: sólidos no Claro e no Escuro, vidro no tema Vidro.",
                    Highlights =
                    [
                        "Nenhuma cor fixa: Surface e CardStroke vêm da paleta ativa.",
                        "No tema Vidro, Surface vira vidro fumê e CardStroke vira a aresta de luz. O fumê escurece a luz atrás do texto; o vidro branco a clareava.",
                        "O fundo vivo é o AmbientBackground do app, não uma cena própria do componente.",
                        "É assim que o app inteiro vira vidro: muda a paleta, e não a marcação.",
                    ],
                    Snippets = [Xaml("Uso", "glass.styled")],
                },
                new()
                {
                    Id = "glass.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "Player, indicador e barra flutuante em vidro, sobre uma cena de luz.",
                    Highlights =
                    [
                        "Aresta com degradê (branco 60% → 4%): a luz parece vir de cima, como no Liquid Glass.",
                        "Cápsulas de 44 px na barra flutuante: alvo de toque confortável sem pesar o vidro.",
                        "Texto sempre branco sobre a cena escura; metadado a 75% de opacidade, nunca abaixo.",
                        "O tema Vidro do app segue a mesma receita, com a luz do fundo se movendo devagar.",
                    ],
                    Snippets =
                    [
                        Xaml("Uso", "glass.custom"),
                        CSharp("Luz ambiente (AmbientBackground.cs)", "control.ambient"),
                        CSharp("Mancha de luz sem anéis (AmbientGrain.cs)", "control.ambientgrain"),
                        CSharp("Caminho das manchas (AmbientScene.cs)", "control.ambientscene"),
                        CSharp("Luz que pende para o toque (AmbientPull.cs)", "control.ambientpull"),
                    ],
                },
            ],
        },
        new()
        {
            Id = "card",
            Name = "Card",
            Icon = "Board24",
            Category = ComponentCategory.Containers,
            Summary = "Agrupa conteúdo relacionado numa superfície.",
            Tags = ["border", "container", "superfície", "cardview", "syncfusion"],
            AddedOn = new DateOnly(2026, 11, 20),
            Docs = new ComponentDocs
            {
                Overview = "No MAUI o card é montado com Border (o Frame está obsoleto desde o .NET 9). O design system padroniza raio de 20, linha fina no lugar de sombra e espaçamentos.",
                Properties =
                [
                    new("StrokeShape", "Forma da borda, ex.: RoundRectangle 16."),
                    new("Stroke / StrokeThickness", "Cor e espessura do contorno."),
                    new("Padding", "Espaço interno do conteúdo."),
                ],
                UseCases = ["Resumos, itens de lista ricos e painéis agrupados."],
                Limitations = ["Border aceita um único filho: use um layout dentro dele."],
            },
            Variants =
            [
                Base("card.base", "Border com os valores padrão."),
                new()
                {
                    Id = "card.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "Card de resumo, card com lista e card clicável do design system.",
                    Highlights =
                    [
                        "Linha fina de 1 px no lugar de sombra: separa sem pesar, nos três temas.",
                        "Uma única ação por card, no botão secundário; o primário fica para a tela.",
                        "Linhas de lista com 56 px de altura mínima e a linha inteira como alvo de toque.",
                        "Com o mouse em cima, o card clicável sobe 2 px e muda de tom aos poucos.",
                    ],
                    Snippets = [Xaml("Uso", "card.styled"), Xaml("Estilos (VaultTheme.xaml)", "styles.card")],
                },
                new()
                {
                    Id = "card.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "Cartão que vira ao tocar: frente com número e nome, verso com o código de segurança.",
                    Highlights =
                    [
                        "Giro em duas metades: troca a face quando o card está de lado, sem piscar.",
                        "As duas faces ocupam o mesmo espaço; o layout em volta não se mexe.",
                        "A dica acima do cartão e o leitor de tela dizem qual face está visível.",
                    ],
                    Snippets = [Xaml("Uso", "card.custom"), CSharp("Controle (FlipCard.cs)", "control.flipcard")],
                },
                new()
                {
                    Id = "card.syncfusion",
                    Title = "Syncfusion Toolkit",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.Syncfusion,
                    PackageId = "Syncfusion.Maui.Toolkit",
                    Summary = "SfCardView com faixa indicadora e arrastar para dispensar, e a pilha do SfCardLayout.",
                    Highlights =
                    [
                        "Faixa colorida na lateral (IndicatorColor) diz o tipo do aviso antes de ler.",
                        "Arrastar para o lado dispensa, com esmaecimento (FadeOutOnSwiping).",
                        "SfCardLayout empilha os cards: o de cima sai e revela o próximo, como num baralho.",
                    ],
                    Snippets = [Xaml("Uso", "card.syncfusion")],
                },
            ],
        },
        new()
        {
            Id = "expander",
            Name = "Expander",
            Icon = "ChevronDown20",
            Category = ComponentCategory.Containers,
            Summary = "Seções que abrem e fecham, sozinhas ou em acordeão.",
            Tags = ["expander", "accordion", "acordeão", "recolher", "faq", "seção", "toolkit"],
            AddedOn = new DateOnly(2026, 11, 28),
            Docs = new ComponentDocs
            {
                Overview = "O MAUI não tem expander. O Base liga e desliga o IsVisible; o Estilizado dá cabeçalho, resumo e seta; o Custom anima a altura e abre uma seção por vez; e as bibliotecas trazem o Expander do CommunityToolkit, o SfExpander e o SfAccordion.",
                Properties =
                [
                    new("IsExpanded", "Se a seção está aberta."),
                    new("Header / Content", "Cabeçalho sempre visível e conteúdo recolhível."),
                    new("ExpandMode", "No acordeão: uma aberta por vez ou várias (SfAccordion)."),
                    new("HeaderIconPosition", "Seta no início ou no fim do cabeçalho (Syncfusion)."),
                ],
                UseCases = ["Perguntas frequentes.", "Seções de configurações e filtros avançados.", "Detalhes secundários de um pedido."],
                Limitations = ["Não esconda o que a pessoa precisa para decidir: deixe um resumo no cabeçalho."],
            },
            Variants =
            [
                Base("expander.base", "Button que mostra e esconde o conteúdo com IsVisible.",
                    "O conteúdo aparece de uma vez e empurra a tela.",
                    "O estado só aparece no texto do botão.",
                    "O leitor de tela não sabe que é uma seção."),
                new()
                {
                    Id = "expander.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "Seções de configurações num card, com resumo no cabeçalho e seta que gira.",
                    Highlights =
                    [
                        "Cabeçalho inteiro tocável, com 56 px de altura mínima.",
                        "Resumo à vista mesmo fechado (\"2,4 de 5 GB\").",
                        "A seta gira 180° e o conteúdo aparece aos poucos.",
                        "Sem animar a altura: isso fica para o Custom.",
                    ],
                    Snippets = [Xaml("Uso", "expander.styled")],
                },
                new()
                {
                    Id = "expander.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "Collapsible em cartão com altura animada e AccordionStack com um aberto por vez.",
                    Highlights =
                    [
                        "O conteúdo é medido e o recorte cresce até ele em 260 ms: a tela desliza em vez de pular.",
                        "O + desenhado gira e vira −; a seção aberta ganha a borda de destaque.",
                        "O preço fica no cabeçalho, visível mesmo fechado.",
                        "Abrir um plano fecha o outro (AllowMultiple libera vários).",
                    ],
                    Snippets = [Xaml("Uso", "expander.custom"), CSharp("Controle (Collapsible.cs)", "control.collapsible")],
                },
                new()
                {
                    Id = "expander.toolkit",
                    Title = "Toolkit Expander",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "CommunityToolkit.Maui",
                    Summary = "Seções recolhíveis de um pedido, com o Expander do CommunityToolkit.",
                    Highlights =
                    [
                        "Cabeçalho inteiro clicável, com 52 px de altura mínima.",
                        "A seta gira 180° para mostrar o estado, além de o conteúdo aparecer.",
                        "Resumo à vista no cabeçalho (ex.: \"Cartão final 4021\") sem precisar abrir.",
                    ],
                    Snippets = [Xaml("Uso", "expander.toolkit")],
                },
                new()
                {
                    Id = "expander.syncfusion",
                    Title = "Syncfusion Expander",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.Syncfusion,
                    PackageId = "Syncfusion.Maui.Toolkit",
                    Summary = "SfExpander com filtros avançados recolhidos e a contagem de filtros ativos no cabeçalho.",
                    Highlights =
                    [
                        "Seta no fim do cabeçalho (HeaderIconPosition) e abertura animada.",
                        "O resumo conta os filtros ligados: dá para saber sem abrir.",
                        "Eventos Expanding e Collapsing permitem cancelar a troca.",
                    ],
                    Snippets = [Xaml("Uso", "expander.syncfusion")],
                },
                new()
                {
                    Id = "expander.accordion",
                    Title = "Syncfusion Accordion",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.Syncfusion,
                    PackageId = "Syncfusion.Maui.Toolkit",
                    Summary = "SfAccordion num card: perguntas frequentes com uma aberta por vez.",
                    Highlights =
                    [
                        "ExpandMode decide se abre uma por vez ou várias; SingleOrNone deixa fechar todas.",
                        "A seta fica no fim do cabeçalho (HeaderIconPosition) e gira ao abrir.",
                        "AutoScrollPosition rola a página até o item aberto.",
                    ],
                    Snippets = [Xaml("Uso", "expander.accordion")],
                },
            ],
        },
        new()
        {
            Id = "list",
            Name = "List",
            Icon = "AppsList24",
            Category = ComponentCategory.Containers,
            Summary = "Lista de itens com separadores, ícones e ações por linha.",
            Tags = ["collectionview", "lista", "swipe", "configurações", "excluir", "desfazer", "seleção", "grupos", "reordenar", "rolagem infinita"],
            AddedOn = new DateOnly(2026, 11, 22),
            Docs = new ComponentDocs
            {
                Overview = "A CollectionView é a lista virtualizada do MAUI. Para listas curtas e estáticas, como configurações, um BindableLayout dentro de um card é mais simples e dá controle total do visual.",
                Properties =
                [
                    new("ItemsSource / ItemTemplate", "Dados e o modelo visual de cada item."),
                    new("SelectionMode", "None, Single ou Multiple."),
                    new("SelectedItems / UpdateSelectedItems", "O que está escolhido, e a troca de tudo de uma vez."),
                    new("Estado visual Selected", "Aplicado pela lista na raiz do template do item escolhido."),
                    new("RemainingItemsThreshold", "Quantos itens antes do fim a lista pede mais; -1 desliga."),
                    new("IsGrouped / GroupHeaderTemplate / GroupFooterTemplate", "Itens em grupos, com cabeçalho e rodapé."),
                    new("ScrollTo", "Rola até um item, com grupo e posição na tela."),
                    new("CanReorderItems / ReorderCompleted", "Arrastar para mudar a ordem, e o aviso no fim."),
                    new("SwipeView.RightItems", "Ações reveladas ao deslizar a linha."),
                    new("FlyoutBase.ContextFlyout", "Menu de clique direito no Windows."),
                ],
                UseCases = ["Caixas de entrada, configurações e resultados de busca."],
                Limitations =
                [
                    "Com o mouse, ninguém descobre que dá para deslizar: ofereça também um menu de contexto.",
                    "BindableLayout não virtualiza; para centenas de itens use CollectionView.",
                    "Reordenar só funciona arrastando: para teclado e leitor de tela, ofereça também botões de subir e descer.",
                    "Dentro de uma página que rola, defina a altura da CollectionView: sem isso, ela monta todos os itens de uma vez.",
                    "Grade e lista vazia não estão aqui: aparecem na Galeria e nos Estados de tela.",
                ],
            },
            Variants =
            [
                Base("list.base", "CollectionView com o visual padrão: seleção, rolagem infinita, grupos e reordenação.",
                    "Escolher um ou vários, com o resultado à vista.",
                    "Perto do fim, a lista busca a próxima página sozinha.",
                    "Grupos com cabeçalho e rodapé, e um atalho para cada letra.",
                    "Arrastar muda a ordem da própria ObservableCollection.") with
                {
                    Snippets =
                    [
                        Xaml("Escolher um", "list.base"),
                        Xaml("Escolher vários", "list.base.multiple"),
                        Xaml("Rolagem infinita", "list.base.endless"),
                        Xaml("Grupos", "list.base.groups"),
                        Xaml("Reordenar", "list.base.reorder"),
                        CSharp("Código (Previews.Base.cs)", "list.base.code"),
                    ],
                },
                new()
                {
                    Id = "list.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "Configurações agrupadas, caixa de entrada com excluir e desfazer, e linhas para escolher uma ou várias.",
                    Highlights =
                    [
                        "Ícone, título, descrição e valor atual na linha: dá para decidir sem abrir.",
                        "Separadores recuados até o texto, alinhando a leitura.",
                        "Excluir por deslize ou clique direito, sem diálogo, e sempre com \"Desfazer\".",
                        "A linha escolhida ganha fundo e uma marca: a cor nunca é o único sinal.",
                    ],
                    Snippets =
                    [
                        Xaml("Uso", "list.styled"),
                        CSharp("Excluir e desfazer", "list.styled.code"),
                        Xaml("Escolher uma ou várias", "list.selection"),
                        CSharp("Seleção (Previews.Selection.cs)", "list.selection.code"),
                        Xaml("Estilo SelectableRow", "style.selectablerow"),
                        CSharp("Marca da linha (RowSelection.cs)", "theming.rowselection"),
                    ],
                },
                new()
                {
                    Id = "list.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "Linhas em cartão com deslizar desenhado: direita arquiva, esquerda exclui.",
                    Highlights =
                    [
                        "Passado um terço da largura, um círculo de cor cresce a partir do ícone: soltar confirma.",
                        "Soltar antes desse ponto devolve a linha ao lugar.",
                        "A linha sai pela borda, e o espaço dela se fecha antes de o item ser removido: a lista não salta.",
                        "No Windows, o botão direito oferece Arquivar e Excluir.",
                    ],
                    Snippets = [Xaml("Uso", "list.custom"), CSharp("Controle (SwipeRow.cs)", "control.swiperow")],
                },
                new()
                {
                    Id = "list.syncfusion",
                    Title = "Syncfusion Toolkit",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.Syncfusion,
                    PackageId = "Syncfusion.Maui.Toolkit",
                    Summary = "SfPullToRefresh numa caixa de entrada: puxar para baixo traz mensagens novas.",
                    Highlights =
                    [
                        "O anel aparece por cima da lista (SlideOnTop) ou a empurra (Push).",
                        "Funciona com o dedo e com o mouse; um botão Atualizar faz o mesmo no desktop.",
                        "Envolve qualquer conteúdo rolável, não só listas.",
                    ],
                    Snippets = [Xaml("Uso", "list.syncfusion")],
                },
            ],
        },
        new()
        {
            Id = "carousel",
            Name = "Carousel",
            Icon = "SlideMultiple24",
            Category = ComponentCategory.Containers,
            Summary = "Conteúdo em cartões horizontais, um de cada vez.",
            Tags = ["carouselview", "indicador", "slides", "onboarding", "paginação"],
            AddedOn = new DateOnly(2026, 11, 23),
            Docs = new ComponentDocs
            {
                Overview = "O CarouselView mostra itens um a um, com rolagem horizontal, e se liga a um IndicatorView. Use para conteúdos de igual importância em que a ordem conta, como um passo a passo.",
                Properties =
                [
                    new("PeekAreaInsets", "Quanto do próximo item fica visível na borda."),
                    new("Position / PositionChanged", "Índice atual e o evento de troca."),
                    new("Loop", "Depois do último item, volta ao primeiro. Desligue em sequências com começo e fim."),
                    new("IndicatorView", "Indicador de posição ligado ao carrossel."),
                ],
                UseCases = ["Telas de boas-vindas e destaques de igual importância."],
                Limitations =
                [
                    "Conteúdo escondido é pouco visto: nunca coloque ali algo essencial.",
                    "No Windows, sem tela de toque, o arrasto não é óbvio: inclua setas.",
                ],
            },
            Variants =
            [
                Base("carousel.base", "CarouselView com IndicatorView padrão."),
                new()
                {
                    Id = "carousel.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "Cartões que deixam ver um pedaço do próximo, com setas, \"2 de 4\" e um indicador que se estica.",
                    Highlights =
                    [
                        "A borda do próximo cartão aparece: fica claro que há mais conteúdo.",
                        "Setas e posição em texto funcionam com mouse, teclado e leitor de tela.",
                        "Nunca avança sozinho e não dá a volta: a pessoa controla o ritmo.",
                        "O ponto atual vira uma barra em 200 ms, sem quicar.",
                    ],
                    Snippets = [Xaml("Uso", "carousel.styled"), CSharp("Indicador e navegação", "carousel.styled.code")],
                },
                new()
                {
                    Id = "carousel.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "Pilha de cartões: o de cima segue o dedo e voa para o fim da pilha ao passar do limite.",
                    Highlights =
                    [
                        "Os de trás descem e encolhem um pouco por nível, como um baralho.",
                        "Soltar antes do limite devolve o cartão ao lugar; nada some por engano.",
                        "Botões Anterior e Próximo fazem o mesmo com mouse e teclado.",
                    ],
                    Snippets = [Xaml("Uso", "carousel.custom"), CSharp("Controle (CardStack.cs)", "control.cardstack")],
                },
                new()
                {
                    Id = "carousel.syncfusion",
                    Title = "Syncfusion Toolkit",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.Syncfusion,
                    PackageId = "Syncfusion.Maui.Toolkit",
                    Summary = "SfCarousel em cover flow: o item do centro na frente, os vizinhos girando e recuando.",
                    Highlights =
                    [
                        "Ângulo (RotationAngle), recuo (ScaleOffset) e espaçamento são propriedades.",
                        "Toque, arraste ou setas do teclado; o contador diz a posição e o título.",
                        "Também tem o modo linear, como o CarouselView do MAUI.",
                    ],
                    Snippets = [Xaml("Uso", "carousel.syncfusion")],
                },
            ],
        },
        new()
        {
            Id = "layout",
            Name = "Layouts",
            Icon = "Grid24",
            Category = ComponentCategory.Containers,
            Summary = "Como dividir a tela: pilha, grade, fila que quebra, bordas, células iguais, mural e roda.",
            Tags = ["layout", "grid", "grade", "flex", "stack", "absolute", "dock", "uniform", "mural", "masonry", "colunas", "responsivo", "radial"],
            AddedOn = new DateOnly(2026, 12, 24),
            Docs = new ComponentDocs
            {
                Overview = "O MAUI traz quatro formas de posicionar: em pilha, em grade, em fila que quebra e em posições exatas. O Grid resolve quase tudo, desde que as linhas e as colunas sejam conhecidas. Para o resto, o CommunityToolkit tem o DockLayout e o UniformItemsLayout, e um layout próprio é uma classe com dois métodos: medir e posicionar.",
                Properties =
                [
                    new("Grid.ColumnDefinitions, RowDefinitions (MAUI)", "Número é fixo, Auto é o tamanho do conteúdo, e * divide o que sobra."),
                    new("FlexLayout.Direction, Wrap, JustifyContent, AlignItems, AlignContent (MAUI)", "Do contêiner: para onde a fila anda, se quebra, como reparte a sobra e como alinha os itens e as linhas."),
                    new("FlexLayout.Grow, Shrink, Order, AlignSelf (MAUI)", "De um item: quanto da sobra ele leva, quanto encolhe, a posição na fila e um alinhamento só dele."),
                    new("AbsoluteLayout.LayoutBounds, LayoutFlags (MAUI)", "Posição e tamanho em pontos ou de 0 a 1 em relação ao pai."),
                    new("DockLayout.DockPosition (Toolkit)", "Top, Bottom, Left, Right ou None. A ordem dos filhos decide quem fica com o canto."),
                    new("DockLayout.ShouldExpandLastChild, HorizontalSpacing, VerticalSpacing (Toolkit)", "O último filho ocupa o resto, e o vão entre os elementos."),
                    new("UniformItemsLayout.MaxColumns, MaxRows (Toolkit)", "Limita as colunas e as linhas. As células têm todas o tamanho da maior."),
                    new("GridLayout.ColumnCount, RowCount, ColumnGridLength, RowGridLength (UraniumUI)", "Um Grid que recebe quantidades no lugar da lista de definições."),
                    new("AutoColumns.MinWidth, AutoColumns.Max", "Num Grid, usa quantas colunas couberem na largura dele."),
                    new("MasonryLayout.MinColumnWidth, FlowLayout.MaxLines, RadialLayout.Turn", "Os layouts próprios: mural, fila com limite de linhas e roda."),
                ],
                UseCases =
                [
                    "Moldura de um app com barra no topo, lateral e rodapé: DockLayout.",
                    "Teclado numérico, calendário e paleta de cores: UniformItemsLayout.",
                    "Filtros e etiquetas de tamanhos variados: FlowLayout.",
                    "Fotos e recados de alturas diferentes: MasonryLayout.",
                ],
                Limitations =
                [
                    "Nenhum destes reaproveita elementos: para listas longas, use a CollectionView.",
                    "O UniformItemsLayout não tem vão entre as células. Cada item traz a própria folga.",
                    "O FlexLayout usa a margem dos itens como vão, e ela não entra na conta da altura.",
                    "No FlexLayout, o AlignContent só aparece quando há mais de uma linha, e o Shrink, quando falta espaço com NoWrap.",
                    "No FlexLayout que quebra, AlignItems=Stretch só funciona com AlignContent=Stretch: com outro valor, os itens ficam com tamanho zero.",
                    "Mudar Grow, Shrink, Order ou AlignSelf de um item pelo código não refaz o FlexLayout: chame InvalidateMeasure.",
                    "Fora dos exemplos: FlexLayout.Basis. O tamanho em pontos faz o papel do WidthRequest, e a porcentagem não funciona no Windows.",
                    "O GridLayout da UraniumUI não move os itens quando o ColumnCount muda: sem refazer as posições, eles se empilham.",
                    "O mural não mantém a ordem de leitura: o próximo item vai para a coluna mais curta, e não para o lado.",
                    "Fora dos exemplos: o SfCardLayout da Syncfusion é uma pilha de cartões, e está em Card.",
                ],
            },
            Variants =
            [
                Base("layout.base", "Os quatro layouts do MAUI, com blocos de cor no lugar do conteúdo.",
                    "Pilha para uma direção, Grid para linhas e colunas, Flex para o que quebra e Absolute para posições exatas.",
                    "No FlexLayout, as propriedades do contêiner e as de um item mudam ao vivo: toque num bloco para escolhê-lo.",
                    "O HorizontalStackLayout corta o que não cabe.") with
                {
                    Snippets = [Xaml("Pilha, grade e posições exatas", "layout.base"), Xaml("FlexLayout", "layout.base.flex"), CSharp("FlexLayout ao vivo (Previews.cs)", "layout.base.flex.code")],
                },
                new()
                {
                    Id = "layout.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "Só com Grid: colunas que cabem na largura, foto sobre a capa, valores alinhados e tela que se rearruma.",
                    Highlights =
                    [
                        "O painel conta as colunas pela própria largura, e não pela da janela.",
                        "Com letra grande, a coluna mínima cresce junto, e o número de colunas diminui.",
                        "A foto fica sobre a capa com RowSpan, sem margem negativa.",
                        "No celular, a imagem fica em cima do texto; nas telas maiores, ao lado.",
                    ],
                    Snippets =
                    [
                        Xaml("Uso", "layout.styled"),
                        CSharp("O controle da largura (Previews.cs)", "layout.styled.code"),
                        CSharp("Colunas automáticas (AutoColumns.cs)", "control.autocolumns"),
                    ],
                },
                new()
                {
                    Id = "layout.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "Três layouts próprios: mural, fila que quebra com limite de linhas e roda, com itens que deslizam ao mudar de lugar.",
                    Highlights =
                    [
                        "Misturar, somar e tirar deslizam cada recado até o lugar novo.",
                        "A fila tem um vão só nas duas direções e diz quantos itens ficaram de fora.",
                        "A roda gira com o dedo, encaixa no item mais próximo e vibra a cada troca.",
                        "Girar só desloca os itens, sem refazer o layout a cada quadro.",
                    ],
                    Snippets =
                    [
                        Xaml("Uso", "layout.custom"),
                        CSharp("A tela (Previews.cs)", "layout.custom.code"),
                        CSharp("Medir, posicionar e deslizar (GlidingLayout.cs)", "control.glidinglayout"),
                        CSharp("Mural", "control.masonry"),
                        CSharp("Fila que quebra", "control.flow"),
                        CSharp("Roda", "control.radial"),
                        CSharp("Roda de escolha (RadialDial.cs)", "control.radialdial"),
                        CSharp("As contas (LayoutPlans.cs)", "control.layoutplans"),
                    ],
                },
                new()
                {
                    Id = "layout.toolkit",
                    Title = "CommunityToolkit",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "CommunityToolkit.Maui",
                    Summary = "DockLayout encosta cada elemento numa borda, e UniformItemsLayout dá a todas as células o mesmo tamanho.",
                    Highlights =
                    [
                        "A moldura de um app em quatro elementos, sem definir linhas nem colunas.",
                        "Mudar a ordem dos filhos muda quem fica com o canto.",
                        "O teclado numérico não diz a linha nem a coluna de nenhuma tecla.",
                    ],
                    Snippets = [Xaml("Uso", "layout.toolkit"), CSharp("Bordas, vão e teclas", "layout.toolkit.code")],
                },
                new()
                {
                    Id = "layout.uranium",
                    Title = "UraniumUI",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "UraniumUI",
                    Summary = "GridLayout: um Grid que recebe o número de linhas e de colunas.",
                    Highlights =
                    [
                        "24 lugares sem escrever uma definição de linha ou de coluna.",
                        "Os itens entram em ordem, sem dizer a linha nem a coluna de cada um.",
                    ],
                    Snippets = [Xaml("Uso", "layout.uranium"), CSharp("Os itens", "layout.uranium.code"), CSharp("Mudar as colunas", "layout.uranium.columns")],
                },
            ],
        },
    ];
}
