using ComponentVault.Core.Models;

namespace ComponentVault.Core.Services.Metadata;

internal static partial class ComponentCatalog
{
    private static IEnumerable<ComponentItem> Feedback() =>
    [
        new()
        {
            Id = "progress",
            Name = "Progress",
            Icon = "Gauge24",
            Category = ComponentCategory.Feedback,
            Summary = "Mostra quanto de uma tarefa já foi feito.",
            Tags = ["progresso", "loading", "carregando", "barra", "anel", "spinner", "etapas"],
            AddedOn = new DateOnly(2026, 11, 22),
            Docs = new ComponentDocs
            {
                Overview = "A ProgressBar mostra quanto já foi feito; o ActivityIndicator, uma espera sem prazo. Um bom indicador sempre diz o que está acontecendo, quanto falta e como cancelar.",
                Properties =
                [
                    new("Progress (ProgressBar)", "Valor de 0 a 1."),
                    new("ProgressTo(valor, ms, easing)", "Anima até o valor; use Linear para progresso real."),
                    new("IsRunning (ActivityIndicator)", "Liga e desliga a animação de espera."),
                    new("ProgressColor / Color", "Cor do preenchimento."),
                ],
                UseCases =
                [
                    "Upload, download e processamento com duração conhecida (barra com porcentagem).",
                    "Fluxos em etapas, como cadastro e checkout.",
                ],
                Limitations =
                [
                    "A ProgressBar nativa não tem rótulo, cantos arredondados nem altura configurável em todas as plataformas.",
                ],
            },
            Variants =
            [
                Base("progress.base", "ProgressBar e ActivityIndicator sem estilo."),
                new()
                {
                    Id = "progress.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "Barra com o nome do arquivo, a porcentagem e o tempo restante; etapas; e carregamento em linha que dá para cancelar.",
                    Highlights =
                    [
                        "Diz o que está carregando, quanto já foi e quanto falta.",
                        "O botão de envio fica desabilitado enquanto o arquivo sobe: nada é enviado duas vezes.",
                        "Etapas mostram onde a pessoa está e o que vem depois.",
                        "Toda espera sem prazo tem uma saída (Cancelar).",
                    ],
                    Snippets = [Xaml("Uso", "progress.styled"), Xaml("Estilos (VaultTheme.xaml)", "styles.controls")],
                },
                new()
                {
                    Id = "progress.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "ProgressRing: anel desenhado com Graphics, animado até o valor, com rótulo central.",
                    Highlights =
                    [
                        "Pontas arredondadas e trilha no tom do tema, idênticas no Android e no Windows.",
                        "Transição de 600 ms até o novo valor, sem passar do ponto.",
                        "O valor é anunciado para leitores de tela.",
                    ],
                    Snippets = [Xaml("Uso", "progress.custom"), CSharp("Desenho (ProgressRing.cs)", "control.progressring")],
                },
                new()
                {
                    Id = "progress.syncfusion",
                    Title = "Syncfusion Toolkit",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.Syncfusion,
                    PackageId = "Syncfusion.Maui.Toolkit",
                    Summary = "Barra linear com progresso secundário e em etapas, e anéis com o valor dentro ou indeterminados.",
                    Highlights =
                    [
                        "SecondaryProgress mostra o que já foi carregado atrás do que foi assistido, como nos players.",
                        "SegmentCount divide a mesma barra em etapas, sem montar várias barras à mão.",
                        "O anel aceita qualquer conteúdo no meio (Content) e pontas arredondadas.",
                        "O modo indeterminado serve para esperas sem prazo, com a mesma espessura e a mesma cor.",
                    ],
                    Snippets = [Xaml("Uso", "progress.syncfusion")],
                },
            ],
        },
        new()
        {
            Id = "skeleton",
            Name = "Skeleton",
            Icon = "Apps24",
            Category = ComponentCategory.Feedback,
            Summary = "Blocos com a forma do conteúdo, enquanto ele carrega.",
            Tags = ["skeleton", "shimmer", "placeholder", "carregando", "loading"],
            AddedOn = new DateOnly(2026, 11, 23),
            Docs = new ComponentDocs
            {
                Overview = "O MAUI não tem skeleton. Ele é montado com BoxViews arredondadas no mesmo layout do conteúdo final e um pulso lento de opacidade.",
                Properties =
                [
                    new("BoxView.CornerRadius", "Arredonda os blocos (círculos para avatar)."),
                    new("Animation + Commit(repeat)", "Pulso que se repete; pare no Unloaded."),
                    new("SemanticProperties.Description", "Anuncia \"Carregando\" para leitores de tela."),
                ],
                UseCases = ["Listas e cards que levam mais de uns 300 ms para chegar da rede."],
                Limitations = ["Em esperas de menos de 300 ms, o skeleton mais pisca do que ajuda."],
            },
            Variants =
            [
                new()
                {
                    Id = "skeleton.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "Lista e card em esqueleto, com pulso de 2,8 s e troca suave pelo conteúdo real.",
                    Highlights =
                    [
                        "A mesma geometria do conteúdo final: nada pula quando os dados chegam.",
                        "Pulso lento (2,8 s) em vez de um brilho que corre: avisa sem chamar atenção.",
                        "A animação para ao sair da tela: nada continua rodando escondido.",
                    ],
                    Snippets = [Xaml("Esqueleto", "skeleton.custom")],
                },
                new()
                {
                    Id = "skeleton.syncfusion",
                    Title = "Syncfusion Toolkit",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.Syncfusion,
                    PackageId = "Syncfusion.Maui.Toolkit",
                    Summary = "SfShimmer com um modelo pronto e com o esqueleto do item real (CustomView).",
                    Highlights =
                    [
                        "Sete modelos prontos (Feed, Profile, Article, Shopping...) para começar sem desenhar.",
                        "CustomView com ShimmerView em círculo e retângulo arredondado imita o item real da lista.",
                        "Uma onda só atravessa todas as formas, em sincronia, em vez de cada bloco piscar sozinho.",
                    ],
                    Snippets = [Xaml("Uso", "skeleton.syncfusion")],
                },
            ],
        },
        new()
        {
            Id = "alert",
            Name = "Alert",
            Icon = "Info24",
            Category = ComponentCategory.Feedback,
            Summary = "Aviso em linha para informação, sucesso, atenção ou erro.",
            Tags = ["alerta", "aviso", "banner", "callout", "mensagem", "erro"],
            AddedOn = new DateOnly(2026, 11, 21),
            Docs = new ComponentDocs
            {
                Overview = "O MAUI não tem aviso em linha (o DisplayAlertAsync é um diálogo modal). O Callout junta ícone, título, texto, ação opcional e botão de fechar, em quatro tons: informação, sucesso, atenção e erro.",
                Properties =
                [
                    new("Kind", "Info, Success, Warning ou Danger: define ícone e tom."),
                    new("Title / Message", "Título curto e uma frase de explicação."),
                    new("ActionText + ActionClicked", "Ação opcional (\"Tentar de novo\")."),
                    new("IsDismissible", "Mostra o botão de fechar com alvo de 44 px."),
                ],
                UseCases =
                [
                    "Problemas que a pessoa precisa conhecer sem ser interrompida.",
                    "Confirmações persistentes no topo de um formulário.",
                ],
                Limitations = ["Para decisões que bloqueiam o fluxo, use um diálogo (Popup)."],
            },
            Variants =
            [
                new()
                {
                    Id = "alert.base",
                    Title = "Base MAUI",
                    Tier = VariantTier.Base,
                    Origin = ComponentOrigin.Native,
                    Summary = "O MAUI não tem aviso em linha: Border e Label montados à mão, sem tom, ícone, ação nem botão de fechar.",
                    Highlights =
                    [
                        "O DisplayAlertAsync existe, mas é modal: bloqueia a tarefa para dar uma notícia.",
                        "Erro e sucesso ficam com a mesma cara; a pessoa precisa ler para saber a gravidade.",
                    ],
                    Snippets = [Xaml("Uso", "alert.base")],
                },
                new()
                {
                    Id = "alert.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "Callout em quatro tons, com ação, fechamento animado e erros que não podem ser dispensados.",
                    Highlights =
                    [
                        "A cor fica no fundo suave e no ícone; o texto segue com contraste alto.",
                        "O título diz o que houve; o texto, o que fazer.",
                        "Erros que exigem ação não têm botão de fechar.",
                        "Ao fechar, o aviso some em 150 ms e libera o espaço.",
                    ],
                    Snippets = [Xaml("Uso", "alert.styled"), CSharp("Controle (Callout.cs)", "control.callout")],
                },
                new()
                {
                    Id = "alert.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "Pilha de avisos, como as notificações agrupadas do iOS: recolhida com profundidade, abre em lista com animação.",
                    Highlights =
                    [
                        "Vários avisos ocupam o espaço de um: o mais recente na frente, a borda de dois atrás.",
                        "Tocar abre a lista com mola; \"Recolher\" volta à pilha.",
                        "Fechar um aviso reorganiza a pilha e atualiza a contagem.",
                        "Fundo opaco atrás de cada aviso: o tom suave do da frente não deixa ver os de trás.",
                    ],
                    Snippets = [Xaml("Uso", "alert.custom"), CSharp("Controle (AlertStack.cs)", "control.alertstack")],
                },
            ],
        },
        new()
        {
            Id = "toast",
            Name = "Toast",
            Icon = "Chat24",
            Category = ComponentCategory.Feedback,
            Summary = "Confirmação breve que some sozinha, com ação opcional.",
            Tags = ["toast", "snackbar", "notificação", "desfazer", "feedback", "toolkit"],
            AddedOn = new DateOnly(2026, 11, 24),
            Docs = new ComponentDocs
            {
                Overview = "O toast confirma uma ação sem interromper. O do CommunityToolkit usa o aviso nativo; o InAppToast fica dentro da tela e aceita ação, como Desfazer.",
                Properties =
                [
                    new("ShowAsync(mensagem, tipo, ação)", "InAppToast: mostra, espera uns 3 s e esconde."),
                    new("Toast.Make(texto, duração, tamanho)", "CommunityToolkit: cria o aviso nativo."),
                    new("ToastDuration", "Short ou Long."),
                ],
                UseCases =
                [
                    "\"Salvo\", \"Copiado\", \"Enviado\".",
                    "Exclusão reversível com Desfazer, no lugar de um diálogo de confirmação.",
                ],
                Limitations =
                [
                    "No Windows, o Toast do Toolkit vira notificação do sistema, fora do app.",
                    "Não use toast para erros que exigem ação: o aviso some antes de ser lido.",
                ],
            },
            Variants =
            [
                new()
                {
                    Id = "toast.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "Aviso montado com Border e Label, que sobe da borda e some em 3 segundos.",
                    Highlights =
                    [
                        "Tinta escura em qualquer tema, para se destacar do conteúdo.",
                        "Ação \"Desfazer\" no próprio aviso, em vez de confirmar antes.",
                        "Mostrar de novo reinicia o tempo em vez de empilhar avisos.",
                        "O leitor de tela anuncia o texto.",
                    ],
                    Snippets = [Xaml("Uso", "toast.styled")],
                },
                new()
                {
                    Id = "toast.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "InAppToast: entra em 200 ms, some em 3 s, substitui o anterior e oferece Desfazer.",
                    Highlights =
                    [
                        "Excluir é imediato e reversível: Desfazer no lugar de \"Tem certeza?\".",
                        "Um aviso novo substitui o anterior em vez de empilhar.",
                        "Anunciado para leitores de tela.",
                        "A superfície invertida (tinta) se destaca em qualquer tema.",
                    ],
                    Snippets = [Xaml("Uso", "toast.custom"), CSharp("Controle (InAppToast.cs)", "control.toast")],
                },
                new()
                {
                    Id = "toast.toolkit",
                    Title = "Toolkit Toast",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "CommunityToolkit.Maui",
                    Summary = "Toast nativo de cada plataforma via CommunityToolkit, com tratamento de erro.",
                    Highlights =
                    [
                        "Uma linha de código e o visual nativo de cada sistema.",
                        "Falha tratada: se a plataforma não aceitar o toast, o app explica em vez de cair.",
                    ],
                    Snippets = [CSharp("Uso", "toast.toolkit")],
                },
            ],
        },
        new()
        {
            Id = "emptystate",
            Name = "Empty state",
            Icon = "DocumentSearch24",
            Category = ComponentCategory.Feedback,
            Summary = "O que mostrar quando não há nada para mostrar.",
            Tags = ["vazio", "sem resultado", "empty", "primeiro uso", "placeholder"],
            AddedOn = new DateOnly(2026, 11, 25),
            Docs = new ComponentDocs
            {
                Overview = "Um estado vazio bem feito diz o que aconteceu, por quê, e oferece uma única saída. No MAUI ele vai no EmptyView da CollectionView ou no lugar do conteúdo.",
                Properties =
                [
                    new("CollectionView.EmptyView", "Conteúdo exibido quando ItemsSource está vazio."),
                    new("Ícone em círculo neutro", "Dá forma à tela sem ilustração pesada."),
                    new("Uma ação", "Primária quando resolve o problema; secundária quando só sugere."),
                ],
                UseCases = ["Busca sem resultado, primeiro uso e listas vazias."],
                Limitations = ["Evite humor ou ilustração em erros: a pessoa está tentando resolver um problema."],
            },
            Variants =
            [
                new()
                {
                    Id = "emptystate.base",
                    Title = "Base MAUI",
                    Tier = VariantTier.Base,
                    Origin = ComponentOrigin.Native,
                    Summary = "CollectionView vazia com EmptyView em texto: a frase aparece solta, sem destaque nem saída.",
                    Highlights =
                    [
                        "EmptyView aceita texto ou qualquer View; só texto é o mínimo possível.",
                        "Não diz por que está vazio nem o que fazer em seguida.",
                    ],
                    Snippets = [Xaml("Uso", "emptystate.base")],
                },
                new()
                {
                    Id = "emptystate.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "Busca sem resultado, primeiro uso e versão compacta em linha.",
                    Highlights =
                    [
                        "O título repete o termo buscado: a pessoa vê o que digitou.",
                        "Uma única ação, a que resolve (Limpar filtros).",
                        "Primeiro uso explica o benefício, e não só que está vazio.",
                        "Versão em linha para listas que não podem ocupar a tela.",
                    ],
                    Snippets = [Xaml("Uso", "emptystate.styled")],
                },
                new()
                {
                    Id = "emptystate.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "Busca sem resultado com ilustração animada desenhada em código e sugestões de busca em chips.",
                    Highlights =
                    [
                        "Ilustração em Microsoft.Maui.Graphics, sem imagem: usa as cores da paleta e acompanha o tema.",
                        "Movimento lento (ciclo de 5 s): dá vida sem competir com o texto.",
                        "Sugestões em chips dizem o que tentar; tocar troca o termo buscado.",
                        "Uma ação só (Limpar filtros), e o conteúdo entra em sequência.",
                    ],
                    Snippets =
                    [
                        Xaml("Uso", "emptystate.custom"),
                        CSharp("Ilustração (SearchIllustration.cs)", "control.searchillustration"),
                    ],
                },
            ],
        },
        new()
        {
            Id = "screenstate",
            Name = "Estados de tela",
            Icon = "ArrowSync24",
            Category = ComponentCategory.Feedback,
            Summary = "Carregando, vazio, erro, sem rede e pronto: a passagem de um para o outro, sem piscar nem perder o conteúdo.",
            Tags = ["estado", "carregando", "loading", "vazio", "erro", "offline", "sem rede", "tentar de novo", "retry", "atualizar", "refresh", "paginação", "state container", "esqueleto", "api", "httpclient", "nuget"],
            AddedOn = new DateOnly(2026, 12, 23),
            Docs = new ComponentDocs
            {
                Overview = "Toda tela que busca dados tem os mesmos estados, e só um vale por vez. O Skeleton e o Empty state mostram dois deles; aqui o assunto é a passagem. Quem decide é o ScreenLoader, em C# puro e com testes: resposta rápida não mostra esqueleto, esqueleto que apareceu não some num piscar, e atualizar nunca tira da tela o que já estava lá.",
                Properties =
                [
                    new("StateContainer.CurrentState (Toolkit)", "Um texto escolhe o StateView. Nulo ou vazio mostra o conteúdo."),
                    new("StateView.StateKey (Toolkit)", "O nome do estado em que aquele elemento aparece."),
                    new("StateContainer.CanStateChange (Toolkit)", "Falso durante a animação. Ligue ao CanExecute dos botões."),
                    new("ChangeStateWithAnimation (Toolkit)", "Troca com o esmaecimento padrão ou com uma animação de saída e uma de entrada. Aceita cancelamento."),
                    new("LazyView (Toolkit)", "LoadViewAsync monta o que é pesado só na primeira vez, e HasLazyViewLoaded diz se já montou."),
                    new("DynamicContentView (UraniumUI)", "Value e uma lista de ValueCondition: Equal, Not, GreaterThan e LessThan, cada uma com um molde."),
                    new("RefreshView, CollectionView.EmptyView, BindableLayout.EmptyView (MAUI)", "Puxar para atualizar e o vazio da própria lista."),
                    new("ScreenLoader", "State, Items, IsRefreshing, RefreshFailed, IsSlow e UpdatedAt. LoadTimes define as três esperas: 0,3 s, 0,5 s e 4 s."),
                    new("ShowWhen.State, ShowWhen.Is, ShowWhen.Says", "Mostram um filho por estado, com esmaecimento, e avisam o leitor de tela."),
                    new("StateSwitcher", "Monta cada caso só na vez dele e anima a altura."),
                    new("AutoSkeleton.IsLoading, AutoSkeleton.IsBlock", "Tira o esqueleto do próprio conteúdo. IsBlock junta um contêiner num bloco só."),
                    new("AutoRetry", "Tenta de novo em 5, 10, 20, 40 e 60 segundos. TryNow não espera o resto."),
                ],
                UseCases =
                [
                    "Qualquer tela que busca dados da rede.",
                    "Painel com várias partes, em que uma pode falhar sem levar as outras.",
                    "Lista longa que carrega por páginas.",
                    "App usado na rua, onde a rede cai e volta.",
                ],
                Limitations =
                [
                    "Só a busca de pacotes, no Estilizado, usa uma API de verdade. Nos outros exemplos, o servidor é de mentira, e dá para escolher a resposta.",
                    "O StateContainer lança uma exceção se o estado mudar no meio de uma animação ou se não houver um StateView com aquele nome. Todos os StateViews são criados junto com a tela, mesmo os que nunca aparecem.",
                    "O DynamicContentView cria o molde de novo a cada troca: um texto digitado dentro dele se perde.",
                    "O AutoSkeleton mede o conteúdo de verdade. Enquanto carrega, os rótulos precisam de um texto qualquer (FallbackValue) para ter tamanho.",
                    "Puxar para atualizar é gesto de toque. No Windows, com mouse, é preciso um botão.",
                    "Fora dos exemplos: a Syncfusion gratuita não tem troca de estados. O SfShimmer está em Skeleton, e o SfPullToRefresh, em List.",
                ],
            },
            Variants =
            [
                Base("screenstate.base", "Gatilhos, VisualStateManager, RefreshView e EmptyView: as peças prontas do MAUI, sem animação na troca.",
                    "Quatro caminhos, sem biblioteca: DataTrigger, VisualStateManager, EmptyView e BindableLayout.EmptyView.",
                    "O RefreshView puxa para atualizar, e o vazio da lista continua puxável.",
                    "Cada gatilho repete o mesmo código: com cinco estados, a tela vira uma lista de condições.") with
                {
                    Snippets = [Xaml("Uso", "screenstate.base"), CSharp("VisualStateManager e RefreshView (Previews.cs)", "screenstate.base.code")],
                },
                new()
                {
                    Id = "screenstate.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "Tela de pedidos com todos os estados, atualização que não perde o conteúdo, partes independentes, carregar mais e uma busca numa API de verdade.",
                    Highlights =
                    [
                        "Resposta em menos de 0,3 s não mostra esqueleto; se ele aparece, fica pelo menos 0,5 s.",
                        "Depois de 4 s, a tela avisa que está demorando e deixa cancelar.",
                        "Vazio, filtro sem resultado, erro do servidor e sem rede têm textos e saídas diferentes.",
                        "Atualizar mantém o conteúdo; se falhar, um aviso diz que o valor é o último que chegou.",
                        "Uma parte que falha não leva as outras, e a página 2 que não veio é pedida sozinha.",
                        "A busca de pacotes vai à API pública do NuGet: espera a pessoa parar de digitar, e cada busca nova cancela a anterior.",
                    ],
                    Snippets =
                    [
                        Xaml("A tela inteira", "screenstate.styled"),
                        Xaml("Tempo, atualização, partes e páginas", "screenstate.styled.timing"),
                        Xaml("Busca numa API de verdade", "screenstate.styled.nuget"),
                        CSharp("A busca no NuGet (NugetSearch.cs)", "screenstate.nuget"),
                        CSharp("A tela (Previews.cs)", "screenstate.styled.code"),
                        CSharp("As regras de tempo (ScreenLoader.cs)", "control.screenloader"),
                        CSharp("Pedidos com filtro", "screenstate.orders"),
                        CSharp("Uma parte da tela", "screenstate.parts"),
                        CSharp("Páginas (PagedList.cs)", "control.pagedlist"),
                        CSharp("Um filho por estado (ShowWhen.cs)", "control.showwhen"),
                        CSharp("A mensagem (StateMessage.cs)", "control.statemessage"),
                    ],
                },
                new()
                {
                    Id = "screenstate.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "Um desenho que se transforma de um estado no outro, esqueleto tirado do próprio conteúdo e nova tentativa automática.",
                    Highlights =
                    [
                        "O anel que gira se fecha e vira marca de pronto, bandeja, triângulo ou nuvem: os pontos do traço andam.",
                        "A altura do cartão acompanha o texto, e mudar de estado no meio da troca é permitido.",
                        "O esqueleto mede cada texto e cada imagem: mudou o layout, ele muda junto.",
                        "Sem rede, tenta sozinho com espera crescente, e na hora em que a conexão volta.",
                    ],
                    Snippets =
                    [
                        Xaml("Uso", "screenstate.custom"),
                        CSharp("A tela (Previews.cs)", "screenstate.custom.code"),
                        CSharp("O desenho (StateScene.cs)", "control.statescene"),
                        CSharp("As formas (StateFigures.cs)", "control.statefigures"),
                        CSharp("Troca com altura (StateSwitcher.cs)", "control.stateswitcher"),
                        CSharp("Esqueleto automático (AutoSkeleton.cs)", "control.autoskeleton"),
                        CSharp("Nova tentativa (AutoRetry.cs)", "control.autoretry"),
                        CSharp("Anel da contagem (RetryRing.cs)", "control.retryring"),
                    ],
                },
                new()
                {
                    Id = "screenstate.toolkit",
                    Title = "CommunityToolkit",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "CommunityToolkit.Maui",
                    Summary = "StateContainer: o estado é um texto da ViewModel, com troca animada e LazyView para o que é pesado.",
                    Highlights =
                    [
                        "Funciona em qualquer layout: o conteúdo de sempre fica onde está, e os outros estados entram no lugar dele.",
                        "Três animações de troca: o esmaecimento pronto e duas próprias.",
                        "CanStateChange desliga os botões durante a animação e evita a exceção da troca no meio.",
                        "O gráfico de 52 barras só é montado quando alguém pede para ver.",
                    ],
                    Snippets =
                    [
                        Xaml("Uso", "screenstate.toolkit"),
                        CSharp("A ViewModel", "screenstate.toolkit.vm"),
                        CSharp("Animações e LazyView", "screenstate.toolkit.code"),
                    ],
                },
                new()
                {
                    Id = "screenstate.uranium",
                    Title = "UraniumUI",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "UraniumUI.Material",
                    Summary = "DynamicContentView: condições sobre um valor, e não só um nome de estado.",
                    Highlights =
                    [
                        "O molde só é criado quando a condição vale.",
                        "Compara números: vazio, quase lá e frete grátis saem da quantidade, sem um estado a mais.",
                        "Not serve de \"todo o resto\".",
                    ],
                    Snippets = [Xaml("Uso", "screenstate.uranium"), CSharp("O carrinho", "screenstate.uranium.vm")],
                },
            ],
        },
        new()
        {
            Id = "tooltip",
            Name = "Tooltip e menu",
            Icon = "ChatBubblesQuestion24",
            Category = ComponentCategory.Feedback,
            Summary = "Dica sobre um elemento, menu de ações junto dele e tour guiado pela tela.",
            Tags = ["tooltip", "dica", "menu de contexto", "popover", "tour", "coach mark", "onboarding"],
            AddedOn = new DateOnly(2026, 12, 21),
            Docs = new ComponentDocs
            {
                Overview = "O MAUI tem dica (ToolTipProperties) e menu de contexto (ContextFlyout), mas com o visual do sistema e pensados para o mouse: no Android, a dica só aparece ao segurar, e o menu não abre. O Estilizado abre balão e menu junto do botão; o Custom faz um tour que destaca um elemento de cada vez.",
                Properties =
                [
                    new("ToolTipProperties.Text", "Dica nativa: passar o mouse no Windows, segurar no Android."),
                    new("FlyoutBase.ContextFlyout", "Menu do botão direito (MenuFlyout), no Windows."),
                    new("Anchor.BoundsIn", "Posição de um elemento dentro de um Grid, para ancorar balão e menu numa camada."),
                    new("Start(steps) (SpotlightTour)", "Começa o tour pelas paradas (alvo, título e texto)."),
                ],
                UseCases =
                [
                    "Explicar um campo ou um número sem ocupar a tela: ⓘ com balão.",
                    "Ações de um item (renomear, compartilhar, excluir) num menu junto dele.",
                    "Mostrar as novidades de uma tela na primeira visita.",
                ],
                Limitations =
                [
                    "Dica que depende de passar o mouse não existe no celular: o que importa precisa estar escrito ou num ⓘ visível.",
                    "Tour longo cansa: três paradas, com \"Pular\" sempre à mão.",
                ],
            },
            Variants =
            [
                new()
                {
                    Id = "tooltip.base",
                    Title = "Base MAUI",
                    Tier = VariantTier.Base,
                    Origin = ComponentOrigin.Native,
                    Summary = "ToolTipProperties num Button e um MenuFlyout no botão direito.",
                    Highlights =
                    [
                        "No Windows, a dica aparece ao passar o mouse, e o menu, com o botão direito.",
                        "No Android, a dica só aparece ao segurar, e ninguém descobre que ela existe.",
                        "O ContextFlyout não abre no Android.",
                    ],
                    Snippets = [Xaml("Uso", "tooltip.base")],
                },
                new()
                {
                    Id = "tooltip.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "Balão num ⓘ visível e menu \"⋯\" com ícones, abertos junto do botão numa camada por cima.",
                    Highlights =
                    [
                        "A dica fica num ⓘ que se vê, porque no celular não há mouse para passar por cima.",
                        "O balão some sozinho em 4 segundos; tocar fora fecha balão e menu.",
                        "A ação destrutiva fica separada no fim do menu, em vermelho.",
                        "Abrem com 120 ms de escala e opacidade, sem sair das bordas do palco.",
                    ],
                    Snippets = [Xaml("Uso", "tooltip.styled"), CSharp("Abrir junto do botão (Previews.cs)", "tooltip.styled.code")],
                },
                new()
                {
                    Id = "tooltip.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "SpotlightTour: escurece a tela e recorta o elemento da vez, com balão e \"1 de 3\".",
                    Highlights =
                    [
                        "O recorte desliza e muda de tamanho até o próximo alvo (380 ms).",
                        "O balão vai para baixo do alvo, ou para cima se não couber.",
                        "\"Pular\" sempre à mão; cada parada é anunciada ao leitor de tela.",
                        "Com \"reduzir movimento\", o recorte pula direto para o alvo.",
                    ],
                    Snippets =
                    [
                        Xaml("Uso", "tooltip.custom"),
                        CSharp("Paradas (Previews.cs)", "tooltip.custom.steps"),
                        CSharp("Controle (SpotlightTour.cs)", "control.spotlighttour"),
                    ],
                },
            ],
        },
    ];
}
