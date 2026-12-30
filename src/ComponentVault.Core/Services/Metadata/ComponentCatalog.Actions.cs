using ComponentVault.Core.Models;

namespace ComponentVault.Core.Services.Metadata;

internal static partial class ComponentCatalog
{
    private static IEnumerable<ComponentItem> Actions() =>
    [
        new()
        {
            Id = "button",
            Name = "Button",
            Icon = "CursorClick24",
            Category = ComponentCategory.Actions,
            Summary = "Dispara uma ação com toque ou clique.",
            Tags = ["botão", "ação", "cta", "material", "carregando"],
            AddedOn = new DateOnly(2026, 11, 10),
            Docs = new ComponentDocs
            {
                Overview = "O Button é o controle de ação mais básico do MAUI. Sem estilo, ele herda o visual da plataforma; com o design system, ganha hierarquia clara (um botão primário por tela), estados de toque e altura mínima de 44 px.",
                Properties =
                [
                    new("Text", "Rótulo: verbo + objeto (\"Salvar rascunho\", não \"OK\")."),
                    new("Command / CommandParameter", "Ação executada no MVVM. Prefira ao evento Clicked."),
                    new("ImageSource + ContentLayout", "Ícone ao lado do texto e sua posição."),
                    new("IsEnabled", "Quando o Command tem CanExecute, é ele quem controla esta propriedade."),
                ],
                UseCases =
                [
                    "Ação principal de uma tela: um único botão primário.",
                    "Ações alternativas no secundário; ações leves no terciário (só texto).",
                ],
                Limitations =
                [
                    "O Button nativo não tem estado de carregamento: é preciso juntar um ActivityIndicator.",
                ],
            },
            Variants =
            [
                Base("button.base", "Button sem nenhum estilo: o que o MAUI entrega de fábrica em cada plataforma."),
                new()
                {
                    Id = "button.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "Botões primário, secundário, terciário e destrutivo, com ícones, tamanhos e estado de carregamento.",
                    Highlights =
                    [
                        "Um só botão primário por tela, na cor de destaque: ele diz qual é a ação principal.",
                        "Ao carregar, o rótulo vira \"Salvando…\" e um segundo toque é ignorado, o que evita o envio duplicado.",
                        "Ao toque, o botão encolhe para 98,5% e desce 1 px: a resposta é imediata, sem quicar.",
                        "O botão só de ícone tem 44×44 e uma descrição para o leitor de tela.",
                    ],
                    Snippets = [Xaml("Uso", "button.styled"), Xaml("Estilos (VaultTheme.xaml)", "styles.button")],
                },
                new()
                {
                    Id = "button.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "Segurar para confirmar uma ação destrutiva: a cor preenche o botão enquanto a pessoa segura.",
                    Highlights =
                    [
                        "Substitui o diálogo \"Tem certeza?\": a confirmação está no próprio gesto, sem tela a mais.",
                        "Soltar antes do fim desfaz o preenchimento; nada acontece por engano.",
                        "Depois de confirmar, o texto diz o que aconteceu e aparece a opção de desfazer.",
                        "Funciona com dedo e com mouse; o resultado é anunciado ao leitor de tela.",
                    ],
                    Snippets = [Xaml("Uso", "button.custom"), CSharp("Controle (HoldButton.cs)", "control.holdbutton")],
                },
                new()
                {
                    Id = "button.uranium",
                    Title = "UraniumUI",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "UraniumUI.Material",
                    Summary = "Botões Material Design 3 via StyleClass, sem escrever estilos à mão.",
                    Highlights =
                    [
                        "As cinco ênfases do Material 3 (filled, tonal, elevated, outlined, text) com uma linha de código cada.",
                        "Os estilos são mesclados só nesta View, para não vazarem para o resto do app.",
                    ],
                    Snippets = [Xaml("Uso", "button.uranium")],
                },
                new()
                {
                    Id = "button.syncfusion",
                    Title = "Syncfusion Toolkit",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.Syncfusion,
                    PackageId = "Syncfusion.Maui.Toolkit",
                    Summary = "SfButton com degradê, modo liga e desliga, contorno tracejado e conteúdo livre.",
                    Highlights =
                    [
                        "Fundo aceita qualquer Brush: degradê da paleta sem desenhar nada.",
                        "IsCheckable faz o mesmo botão ligar e desligar, e o texto diz o estado.",
                        "O contorno tracejado (DashArray) faz do botão uma área de soltar arquivos, com o ícone acima do texto.",
                        "Content aceita qualquer layout: ícone, título e detalhe dentro do botão.",
                    ],
                    Snippets = [Xaml("Uso", "button.syncfusion")],
                },
            ],
        },
        new()
        {
            Id = "chips",
            Name = "Chips",
            Icon = "Tag24",
            Category = ComponentCategory.Actions,
            Summary = "Opções compactas para escolher, filtrar ou listar tags.",
            Tags = ["chip", "tag", "filtro", "seleção", "pílula"],
            AddedOn = new DateOnly(2026, 11, 24),
            Docs = new ComponentDocs
            {
                Overview = "O MAUI não tem chips. Eles são montados com Border, Label e TapGestureRecognizer sobre uma coleção; o estado selecionado vem da ViewModel.",
                Properties =
                [
                    new("BindableLayout.ItemsSource", "Coleção de chips (FlexLayout com Wrap quebra a linha)."),
                    new("IsSelected (no item)", "Estado de cada chip, ligado por DataTrigger."),
                    new("TapGestureRecognizer", "Alterna ou remove o chip."),
                ],
                UseCases =
                [
                    "Filtros rápidos acima de uma lista.",
                    "Tags digitadas pela pessoa num formulário.",
                ],
                Limitations =
                [
                    "Com muitos itens, prefira um Picker ou uma lista: chips servem para até umas oito opções.",
                ],
            },
            Variants =
            [
                new()
                {
                    Id = "chips.base",
                    Title = "Base MAUI",
                    Tier = VariantTier.Base,
                    Origin = ComponentOrigin.Native,
                    Summary = "O MAUI não tem chips: RadioButton para escolher um e CheckBox para filtrar vários.",
                    Highlights =
                    [
                        "Funciona e é acessível, mas ocupa mais espaço e não lembra um chip.",
                        "O CheckBox não tem rótulo: o texto vai num Label ao lado.",
                        "No Windows, o CheckBox reserva cerca de 120 px de largura, e o rótulo fica longe da caixa.",
                    ],
                    Snippets = [Xaml("Escolha", "chips.base"), Xaml("Filtro", "chips.base.filter")],
                },
                new()
                {
                    Id = "chips.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "Chips de escolha, de filtro e de entrada, com 36 px de altura.",
                    Highlights =
                    [
                        "Na escolha, há sempre exatamente um ativo; o filtro aceita vários.",
                        "O filtro ativo ganha um check, para o estado não depender só da cor.",
                        "O resumo abaixo diz em texto o que está sendo filtrado.",
                        "Nas tags removíveis, o X tem um alvo de toque próprio.",
                    ],
                    Snippets = [Xaml("Uso", "chips.styled")],
                },
                new()
                {
                    Id = "chips.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "Escolha com uma pílula que desliza até o chip tocado; filtro em que o check entra com animação.",
                    Highlights =
                    [
                        "Uma pílula só para a escolha: o olho acompanha a mudança, em vez de ver dois chips trocarem de cor.",
                        "No filtro, o chip abre espaço e o check cresce dentro dele; ao ligar, dá um pulo de 6%.",
                        "O estado continua legível sem cor: check no filtro, texto em destaque na escolha.",
                        "O deslize é o mesmo SlidingIndicator da barra de navegação e das abas do app.",
                    ],
                    Snippets =
                    [
                        Xaml("Escolha", "chips.custom"),
                        Xaml("Filtro", "chips.custom.filter"),
                        CSharp("ChoiceChipGroup (ChipControls.cs)", "control.choicechips"),
                        CSharp("FilterChip (ChipControls.cs)", "control.filterchip"),
                    ],
                },
                new()
                {
                    Id = "chips.syncfusion",
                    Title = "Syncfusion Toolkit",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.Syncfusion,
                    PackageId = "Syncfusion.Maui.Toolkit",
                    Summary = "SfChipGroup nos tipos escolha, filtro e entrada, com as cores do design system.",
                    Highlights =
                    [
                        "ChipType troca o comportamento: Choice (um), Filter (vários, com check), Input (com remover).",
                        "Um estilo só para os três grupos: altura de 36 px, raio de pílula e fonte do design system.",
                        "Escolha preenchida na cor de destaque; filtro no tom leve, para os dois não competirem.",
                    ],
                    Snippets = [Xaml("Uso", "chips.syncfusion")],
                },
            ],
        },
        new()
        {
            Id = "fab",
            Name = "FAB",
            Icon = "Add24",
            Category = ComponentCategory.Actions,
            Summary = "Botão flutuante com a ação principal da tela, sozinho ou abrindo um leque de ações.",
            Tags = ["fab", "botão flutuante", "speed dial", "leque", "criar", "ação principal"],
            AddedOn = new DateOnly(2026, 11, 28),
            Docs = new ComponentDocs
            {
                Overview = "O MAUI não tem botão flutuante. O Base usa um Button redondo no canto do Grid; o Estilizado é um FAB estendido que encolhe ao rolar; e o Custom abre as ações em leque a partir do próprio botão. Nenhuma biblioteca livre com .NET 10 traz um FAB pronto.",
                Properties =
                [
                    new("HorizontalOptions / VerticalOptions = End", "Prende o botão no canto do Grid, por cima do conteúdo."),
                    new("Actions", "Ações do leque, com ícone e rótulo (SpeedDial)."),
                    new("ActionInvoked (evento)", "Disparado ao tocar numa ação do leque."),
                ],
                UseCases = ["A ação principal de uma lista: nova nota, novo e-mail, novo item.", "Até quatro formas de criar algo, num leque."],
                Limitations = ["Um FAB por tela. Ações secundárias ficam na barra ou num menu."],
            },
            Variants =
            [
                Base("fab.base", "Button redondo no canto do Grid, que abre a lista de ações nativa.",
                    "O + é texto e muda com a fonte da plataforma.",
                    "As opções abrem num diálogo genérico, longe do botão."),
                new()
                {
                    Id = "fab.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "FAB estendido com ícone e rótulo, que encolhe até o círculo ao rolar a lista.",
                    Highlights =
                    [
                        "O rótulo diz a ação (\"Nova nota\") enquanto a lista está no topo.",
                        "Rolar para baixo recolhe o rótulo; rolar para cima estende de novo.",
                        "Cantos de 18 e sombra, para flutuar sobre o conteúdo.",
                    ],
                    Snippets = [Xaml("Uso", "fab.styled")],
                },
                new()
                {
                    Id = "fab.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "SpeedDial: o + vira × e as ações saem do botão num quarto de círculo, com mola.",
                    Highlights =
                    [
                        "As ações aparecem junto do dedo, e não num diálogo no meio da tela.",
                        "Saem uma depois da outra (40 ms) e voltam na ordem inversa.",
                        "O fundo escurece; tocar fora ou numa ação fecha.",
                        "Cada ação tem rótulo, também para o leitor de tela.",
                    ],
                    Snippets = [Xaml("Uso", "fab.custom"), CSharp("Controle (SpeedDial.cs)", "control.speeddial")],
                },
            ],
        },
        new()
        {
            Id = "touch",
            Name = "Toque",
            Icon = "TapSingle24",
            Category = ComponentCategory.Actions,
            Summary = "Tudo o que um elemento pode responder ao dedo e ao mouse: tocar, segurar, deslizar, arrastar e inclinar.",
            Tags = ["toque", "gesto", "toque longo", "segurar", "long press", "toque duplo", "deslizar", "arrastar", "soltar", "drag and drop", "pinça", "hover", "ripple", "onda", "touch behavior"],
            AddedOn = new DateOnly(2026, 12, 24),
            Docs = new ComponentDocs
            {
                Overview = "Um botão já vem com resposta ao toque; um cartão, uma foto ou uma linha de lista, não. No MAUI, os reconhecedores de gesto dizem o que aconteceu, e o visual fica por sua conta. Faltam nele o toque longo e a resposta visual, e é isso que as três bibliotecas trazem, cada uma de um jeito.",
                Properties =
                [
                    new("TapGestureRecognizer (MAUI)", "NumberOfTapsRequired para o toque duplo, Buttons para o botão direito e GetPosition para o ponto."),
                    new("PointerGestureRecognizer (MAUI)", "Entrou, saiu, andou, pressionou e soltou, com a posição."),
                    new("SwipeGestureRecognizer, PanGestureRecognizer, PinchGestureRecognizer (MAUI)", "Deslizar com Direction e Threshold, arrastar com TotalX e TotalY, e pinça com Scale."),
                    new("DragGestureRecognizer, DropGestureRecognizer (MAUI)", "Arrastar e soltar com o visual do sistema, até entre apps."),
                    new("TouchBehavior.Default*, Hovered*, Pressed* (Toolkit)", "Opacity, Scale, TranslationX/Y, Rotation, RotationX/Y e BackgroundColor de cada estado, com duração e curva próprias."),
                    new("TouchBehavior.Command, LongPressCommand, LongPressDuration (Toolkit)", "Toque e toque longo. Com LongPressCommand definido, o toque longo não dispara o Command."),
                    new("TouchBehavior.DisallowTouchThreshold (Toolkit)", "Quanto o dedo pode andar antes de o toque deixar de valer. 0 não limita."),
                    new("ImageTouchBehavior (Toolkit)", "Uma imagem e um Aspect para cada estado."),
                    new("SfEffectsView.TouchDownEffects, TouchUpEffects, LongPressEffects (Syncfusion)", "Ripple, Highlight, Scale, Rotation e Selection, sozinhos ou somados."),
                    new("StatefulContentView (UraniumUI)", "PressedCommand, TappedCommand, LongPressCommand, HoverCommand e HoverExitCommand. IsFocusable aceita o teclado."),
                    new("LongPress.Held, LongPress.Tapped", "Toque e toque longo em MAUI puro, para qualquer elemento."),
                    new("TouchReader", "Dá nome ao gesto a partir de encostar, andar e soltar. Folga de 10 pontos, 0,5 s para segurar e 0,3 s entre dois toques."),
                    new("TiltCard.MaxTilt, RippleTile.IsOn, HoldStepper.Value", "Os três controles desenhados à mão."),
                ],
                UseCases =
                [
                    "Cartão, foto ou linha de lista que abre algo.",
                    "Escolher vários itens de uma lista, segurando o primeiro.",
                    "Organizar tarefas em colunas.",
                    "Aumentar um número sem tocar cem vezes.",
                ],
                Limitations =
                [
                    "Gesto é atalho, e não o único caminho: quem usa leitor de tela, teclado ou só uma mão precisa de um botão que faça o mesmo.",
                    "Passar o mouse por cima não existe no celular. O que importa não pode depender disso.",
                    "O toque simples também dispara no toque duplo. Com os dois no mesmo elemento, o simples precisa esperar.",
                    "No Android, a rolagem da página toma o arrasto. Quem arrasta precisa avisar (Drag.SetAxis).",
                    "No Windows, o TouchBehavior não vê o clique num Button: use o Command do próprio botão.",
                    "No Android, o StatefulContentView chama também o TappedCommand ao soltar depois do toque longo.",
                    "Fora dos exemplos: o AutoResetEffects da Syncfusion repete os mesmos efeitos do TouchDownEffects, e a posição do ponteiro em relação à janela é o mesmo GetPosition com nulo.",
                ],
            },
            Variants =
            [
                Base("touch.base", "Os sete reconhecedores de gesto do MAUI, sem nenhuma resposta visual.",
                    "Toque, toque duplo, botão direito, ponteiro, deslizar, arrastar, pinça e arrastar e soltar.",
                    "Funcionam em qualquer elemento, mas nada muda na tela por conta própria.",
                    "Não há reconhecedor de toque longo.") with
                {
                    Snippets = [Xaml("Uso", "touch.base"), CSharp("Os eventos (Previews.cs)", "touch.base.code")],
                },
                new()
                {
                    Id = "touch.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "Cartão que responde, foto que se curte com dois toques, lista com seleção e tarefas que se arrastam.",
                    Highlights =
                    [
                        "O cartão encolhe em 90 ms: a resposta chega antes de a ação terminar.",
                        "Todo gesto tem um botão que faz o mesmo: Curtir, Selecionar e a seta que troca de coluna.",
                        "O toque duplo só curte: tocar rápido demais não desfaz a curtida sem querer.",
                        "Segurar vibra na hora em que passa a valer, com o dedo ainda em cima.",
                        "A coluna que vai receber a tarefa acende enquanto se arrasta.",
                    ],
                    Snippets =
                    [
                        Xaml("Uso", "touch.styled"),
                        CSharp("Curtir com dois toques", "touch.styled.like"),
                        CSharp("Selecionar na lista", "touch.styled.select"),
                        CSharp("Arrastar entre colunas", "touch.styled.drag"),
                        CSharp("Toque longo (LongPress.cs)", "control.longpress"),
                        CSharp("Entrada e toque (Motion.cs)", "control.motion"),
                    ],
                },
                new()
                {
                    Id = "touch.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "Área que reconhece o gesto e desenha o caminho do dedo, cor que nasce no ponto tocado, cartão que se inclina e número que acelera.",
                    Highlights =
                    [
                        "Um anel se fecha em volta do dedo parado até virar toque longo.",
                        "A onda não é enfeite: ela é a troca de ligado para desligado.",
                        "O ingresso se inclina para o dedo, e o reflexo anda junto. No Windows, basta passar o mouse.",
                        "Segurar o + acelera a contagem, que passa a andar de 5 em 5 e de 10 em 10, sempre em números redondos.",
                    ],
                    Snippets =
                    [
                        Xaml("Uso", "touch.custom"),
                        CSharp("O nome do gesto (Previews.cs)", "touch.custom.code"),
                        CSharp("As regras do gesto (TouchReader.cs)", "control.touchreader"),
                        CSharp("O desenho (TouchPad.cs)", "control.touchpad"),
                        CSharp("Bloco com onda (RippleTile.cs)", "control.rippletile"),
                        CSharp("Cartão que se inclina (TiltCard.cs)", "control.tiltcard"),
                        CSharp("Segurar acelera (HoldStepper.cs)", "control.holdstepper"),
                        CSharp("As contas (TouchMath.cs)", "control.touchmath"),
                    ],
                },
                new()
                {
                    Id = "touch.toolkit",
                    Title = "CommunityToolkit",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "CommunityToolkit.Maui",
                    Summary = "TouchBehavior: um valor para cada estado do toque, com toque longo e imagem que troca.",
                    Highlights =
                    [
                        "Tamanho, opacidade, cor, posição e giro, cada um com um valor em repouso, com o mouse e pressionado.",
                        "Duração e curva por estado: entra rápido e volta com calma.",
                        "O toque longo tem comando e tempo próprios.",
                        "Usa os estados Unpressed, Hovered e Pressed, que mudam até o que está dentro do elemento.",
                    ],
                    Snippets = [Xaml("Uso", "touch.toolkit"), CSharp("Os comandos", "touch.toolkit.code")],
                },
                new()
                {
                    Id = "touch.syncfusion",
                    Title = "Syncfusion",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.Syncfusion,
                    PackageId = "Syncfusion.Maui.Toolkit",
                    Summary = "SfEffectsView: onda, realce, tamanho, giro e seleção em volta de qualquer conteúdo.",
                    Highlights =
                    [
                        "Efeitos separados para encostar, soltar e segurar, que podem se somar.",
                        "A onda sai do ponto tocado, com tamanho inicial, duração e esmaecimento ajustáveis.",
                        "Selection guarda o estado em IsSelected, para listas com escolha.",
                    ],
                    Snippets = [Xaml("Uso", "touch.syncfusion"), CSharp("Os eventos", "touch.syncfusion.code")],
                },
                new()
                {
                    Id = "touch.uranium",
                    Title = "UraniumUI",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "UraniumUI",
                    Summary = "StatefulContentView: qualquer conteúdo vira botão, com um comando por momento do toque.",
                    Highlights =
                    [
                        "Cinco comandos: pressionou, tocou, segurou, entrou e saiu.",
                        "Os estados visuais têm os nomes do Button: Normal, PointerOver e Pressed.",
                        "É o único dos três que também recebe o foco do teclado.",
                    ],
                    Snippets = [Xaml("Uso", "touch.uranium"), CSharp("Os comandos", "touch.uranium.code")],
                },
            ],
        },
    ];
}
