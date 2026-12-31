using ComponentVault.Core.Models;

namespace ComponentVault.Core.Services.Metadata;

internal static partial class ComponentCatalog
{
    private static IEnumerable<ComponentItem> Display() =>
    [
        new()
        {
            Id = "badge",
            Name = "Badge",
            Icon = "Tag24",
            Category = ComponentCategory.Display,
            Summary = "Rótulo curto de origem, status ou contagem.",
            Tags = ["badge", "chip", "tag", "status", "origem", "contador"],
            AddedOn = new DateOnly(2026, 11, 25),
            Docs = new ComponentDocs
            {
                Overview = "O MAUI não tem um controle de badge. O Base mostra como montá-lo com Border e Label; o Custom põe tudo no OriginBadge (o mesmo que o app usa) e cobre status e contadores.",
                Properties =
                [
                    new("Kind (OriginBadge)", "De onde vem o componente (Base, Estilizado, Custom, Biblioteca...): define o texto e a cor do ponto."),
                    new("IsCompact (OriginBadge)", "Versão menor para listas."),
                    new("Text (OriginBadge)", "Substitui o texto padrão (ex.: \"v2\")."),
                ],
                UseCases = ["Status de item, origem e contagem de não lidos."],
                Limitations = ["Texto longo quebra o formato: use uma ou duas palavras."],
            },
            Variants =
            [
                Base("badge.base", "Border + Label montados à mão, com cores fixas."),
                new()
                {
                    Id = "badge.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "OriginBadge neutro com ponto colorido, status em tons suaves e contadores sobre ícones.",
                    Highlights =
                    [
                        "Só o ponto tem cor: a interface continua neutra.",
                        "Status com fundo suave e texto escuro da mesma família, nunca branco sobre cor forte.",
                        "Contador cresce com o número (99+) e tem anel da cor da superfície.",
                        "Cada ícone com contador descreve o número para leitores de tela.",
                    ],
                    Snippets = [Xaml("Uso", "badge.custom"), CSharp("Controle (OriginBadge.cs)", "control.badge")],
                },
            ],
        },
        new()
        {
            Id = "avatar",
            Name = "Avatar",
            Icon = "PersonCircle24",
            Category = ComponentCategory.Display,
            Summary = "Representa uma pessoa com foto ou iniciais.",
            Tags = ["avatar", "foto", "perfil", "iniciais", "usuário", "toolkit"],
            AddedOn = new DateOnly(2026, 11, 19),
            Docs = new ComponentDocs
            {
                Overview = "Sem biblioteca, o avatar é um Border arredondado com Label. O AvatarView do CommunityToolkit cuida da imagem, das iniciais que entram no lugar dela quando falta, da borda e do raio.",
                Properties =
                [
                    new("Text", "Iniciais exibidas quando não há imagem."),
                    new("ImageSource", "Foto; se falhar, as iniciais aparecem."),
                    new("CornerRadius", "Metade do tamanho para um círculo."),
                    new("BorderColor / BorderWidth", "Anel; em grupos, da cor da superfície."),
                ],
                UseCases = ["Listas de pessoas, comentários, autoria e presença."],
                Limitations = ["O tamanho e o raio precisam ser definidos juntos; não há tamanhos prontos."],
            },
            Variants =
            [
                Base("avatar.base", "Border circular com Label, cores fixas."),
                new()
                {
                    Id = "avatar.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "Estilos por tamanho, tons da paleta por pessoa, grupo sobreposto e ponto de status.",
                    Highlights =
                    [
                        "Três tamanhos (32, 40 e 56 px) com a fonte já proporcional.",
                        "Grupo sobreposto com anel da cor do card e o restante resumido em \"+3\".",
                        "Ponto de status com borda, legível sobre qualquer tom.",
                        "Só tokens: troca de tema sem tocar em cor.",
                    ],
                    Snippets = [Xaml("Uso", "avatar.styled")],
                },
                new()
                {
                    Id = "avatar.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "Anel de stories no degradê da paleta e status desenhado na borda do avatar.",
                    Highlights =
                    [
                        "Anel em degradê no que é novo e cinza fino no que já foi visto: dá para reconhecer a novidade de relance.",
                        "Status com forma própria (traço no ocupado, lua no ausente), não só cor.",
                        "O ponto de status é recortado do avatar por um contorno na cor da superfície.",
                    ],
                    Snippets = [Xaml("Uso", "avatar.custom"), CSharp("Controle (StoryAvatar.cs)", "control.storyavatar")],
                },
                new()
                {
                    Id = "avatar.toolkit",
                    Title = "Toolkit AvatarView",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "CommunityToolkit.Maui",
                    Summary = "Tamanhos 32 a 72, grupo sobreposto com \"+3\" e linha de lista com presença.",
                    Highlights =
                    [
                        "Iniciais em fundo neutro: nada de cor aleatória por pessoa.",
                        "No grupo, um anel da cor da superfície separa um avatar do outro.",
                        "O grupo descreve quem está nele para leitores de tela.",
                        "Presença com ponto verde e texto (\"online\"), não só cor.",
                    ],
                    Snippets = [Xaml("Uso", "avatar.toolkit")],
                },
            ],
        },
        new()
        {
            Id = "icons",
            Name = "Ícones",
            Icon = "Sparkle24",
            Category = ComponentCategory.Display,
            Summary = "Ícones consistentes em qualquer tamanho e cor.",
            Tags = ["ícone", "icons", "fluent", "fonte", "glifo", "mauiicons"],
            AddedOn = new DateOnly(2026, 11, 20),
            Docs = new ComponentDocs
            {
                Overview = "O MAUI desenha ícones com FontImageSource, mas não traz nenhum conjunto. O MauiIcons empacota o Fluent (e outros) com um controle e extensões XAML.",
                Properties =
                [
                    new("Icon", "Valor do enum, ex.: FluentIcons.Home24."),
                    new("IconSize / IconColor", "Tamanho em pontos e cor (aceita AppThemeResource)."),
                    new("IconSuffix", "Texto ao lado do ícone."),
                ],
                UseCases = ["Navegação, ações e estados em toda a interface."],
                Limitations = ["O conjunto Fluent desta versão só traz o estilo Regular (sem variantes preenchidas)."],
            },
            Variants =
            [
                Base("icons.base", "FontImageSource com glifos Unicode da fonte do sistema."),
                new()
                {
                    Id = "icons.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "Os mesmos glifos Unicode com escala fixa, cor da paleta e contêineres por estado.",
                    Highlights =
                    [
                        "Escala de 16, 20, 24 e 32 px, sempre na cor da tinta.",
                        "Contêiner de 40 px com o par fundo/ícone de cada estado.",
                        "Ícone e rótulo centralizados na mesma linha.",
                        "Mostra o limite do Unicode: conjunto pequeno e desenho que varia por plataforma.",
                    ],
                    Snippets = [Xaml("Uso", "icons.styled")],
                },
                new()
                {
                    Id = "icons.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "Ícones desenhados que se transformam: menu em X, play em pausa e curtir com explosão.",
                    Highlights =
                    [
                        "A forma muda no lugar (320 ms), em vez de trocar um glifo pelo outro.",
                        "Cada desenho interpola os próprios pontos com Microsoft.Maui.Graphics.",
                        "O coração pula e solta seis pontos só ao curtir; descurtir é discreto.",
                        "O leitor de tela ouve a ação do próximo toque (\"Pausar\", \"Fechar menu\").",
                    ],
                    Snippets = [Xaml("Uso", "icons.custom"), CSharp("Controle (AnimatedIcon.cs)", "control.animatedicon")],
                },
                new()
                {
                    Id = "icons.mauiicons",
                    Title = "MauiIcons Fluent",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "AathifMahir.Maui.MauiIcons.Fluent",
                    Summary = "Tamanhos, cores de estado, ícone com texto e uma galeria do conjunto Fluent.",
                    Highlights =
                    [
                        "Desenho idêntico em todas as plataformas, independente da fonte do sistema.",
                        "Cor pela tinta do tema; o destaque fica para o estado ativo.",
                        "Grade de tamanhos 16/20/24/32 para alinhar com o texto.",
                    ],
                    Snippets = [Xaml("Uso", "icons.mauiicons")],
                },
            ],
        },
        new()
        {
            Id = "timeline",
            Name = "Timeline",
            Icon = "Timeline24",
            Category = ComponentCategory.Display,
            Summary = "Etapas em ordem: o que já aconteceu, o que acontece agora e o que falta.",
            Tags = ["linha do tempo", "timeline", "rastreio", "etapas", "histórico", "pedido"],
            AddedOn = new DateOnly(2026, 12, 21),
            Docs = new ComponentDocs
            {
                Overview = "O MAUI não tem linha do tempo. O Estilizado monta cada etapa num Grid com ponto e trecho de linha; o Custom desenha o trilho num GraphicsView ao lado dos textos, com o progresso animado até a etapa atual.",
                Properties =
                [
                    new("Steps (TrackingTimeline)", "Etapas, com título, detalhe e horário."),
                    new("CurrentIndex (TrackingTimeline)", "Etapa atual; mudar o valor anima o progresso até ela."),
                ],
                UseCases =
                [
                    "Acompanhar um pedido, uma entrega ou um chamado.",
                    "Histórico de uma conta ou de um documento.",
                ],
                Limitations =
                [
                    "Para muitas etapas (um histórico longo), use uma lista virtualizada com o mesmo desenho por item.",
                ],
            },
            Variants =
            [
                Base("timeline.base", "Labels empilhados com data e etapa.",
                    "Todas as etapas têm o mesmo peso: não se vê o que passou, o que é agora e o que falta.",
                    "Sem linha nem ponto, a ordem depende só de ler as datas."),
                new()
                {
                    Id = "timeline.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "Acompanhamento de pedido com ponto e trecho de linha por etapa, com os tokens do design system.",
                    Highlights =
                    [
                        "Passado na cor de destaque, etapa atual com anel e \"Agora\", futuro apagado.",
                        "A linha é feita de um trecho por etapa, então a cor muda exatamente no ponto atual.",
                        "Só Grid, Border e BoxView: nada desenhado à mão.",
                    ],
                    Snippets = [Xaml("Uso", "timeline.styled")],
                },
                new()
                {
                    Id = "timeline.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "TrackingTimeline: trilho desenhado com progresso animado, check nas etapas feitas e pulso na atual.",
                    Highlights =
                    [
                        "O progresso percorre o trilho até a etapa atual: 700 ms ao abrir, 420 ms a cada avanço.",
                        "Textos são Labels comuns: leitor de tela e fonte grande continuam funcionando.",
                        "A etapa atual pulsa devagar; com \"reduzir movimento\" ligado, fica parada.",
                    ],
                    Snippets =
                    [
                        Xaml("Uso", "timeline.custom"),
                        CSharp("Etapas (Previews.cs)", "timeline.custom.steps"),
                        CSharp("Controle (TrackingTimeline.cs)", "control.trackingtimeline"),
                    ],
                },
            ],
        },
        new()
        {
            Id = "image",
            Name = "Imagem",
            Icon = "Image24",
            Category = ComponentCategory.Display,
            Summary = "Foto com proporção, carregamento e zoom.",
            Tags = ["imagem", "foto", "zoom", "pinça", "aspect", "carregando"],
            AddedOn = new DateOnly(2026, 12, 21),
            Docs = new ComponentDocs
            {
                Overview = "O Image do MAUI mostra a foto e escolhe como ela cabe (Aspect). O Estilizado dá cantos, proporção pela largura, espera e legenda; o Custom amplia com pinça, arrasto e toque duplo.",
                Properties =
                [
                    new("Aspect", "AspectFit (inteira, com faixas), AspectFill (corta as bordas) ou Fill (estica)."),
                    new("Source", "Arquivo do app, endereço na web ou stream."),
                    new("ZoomBy / Reset (ZoomImage)", "Amplia em torno do centro e volta ao normal, para botões e teclado."),
                ],
                UseCases =
                [
                    "Capa de um item, foto de perfil, ilustração de um artigo.",
                    "Ver detalhes de uma foto: documento, mapa, produto.",
                ],
                Limitations =
                [
                    "Fotos grandes pesam na memória: no celular, carregue no tamanho em que vão aparecer.",
                ],
            },
            Variants =
            [
                Base("image.base", "Image com os três Aspect lado a lado.",
                    "Fill estica e deforma a foto.",
                    "Não arredonda cantos, não mostra nada enquanto carrega e não dá zoom."),
                new()
                {
                    Id = "image.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "Foto em 16:9 pela largura, cantos de 20, bloco pulsando enquanto carrega e legenda sobre degradê.",
                    Highlights =
                    [
                        "A proporção vem da largura: a mesma foto cabe no celular e no desktop, sem altura fixa.",
                        "Enquanto carrega, um bloco pulsa no lugar; a foto aparece aos poucos, sem mexer no layout.",
                        "A legenda fica sobre um degradê escuro, legível em qualquer foto e tema.",
                    ],
                    Snippets = [Xaml("Uso", "image.styled"), CSharp("Proporção e carregamento (Previews.cs)", "image.styled.code")],
                },
                new()
                {
                    Id = "image.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "ZoomImage: pinça com o ponto entre os dedos parado, arrasto quando ampliada e toque duplo no ponto tocado.",
                    Highlights =
                    [
                        "O que está entre os dedos continua entre os dedos enquanto se amplia.",
                        "Toque duplo amplia 2,5× onde se tocou, ou volta ao normal.",
                        "A imagem nunca descola das bordas: o arrasto para nelas.",
                        "Botões − e + para quem usa mouse, e o selo diz quanto está ampliado.",
                    ],
                    Snippets = [Xaml("Uso", "image.custom"), CSharp("Controle (ZoomImage.cs)", "control.zoomimage")],
                },
            ],
        },
        new()
        {
            Id = "gallery",
            Name = "Galeria",
            Icon = "ImageMultiple24",
            Category = ComponentCategory.Display,
            Summary = "Fotos em grade que abrem em tela cheia.",
            Tags = ["galeria", "fotos", "lightbox", "grade", "mosaico", "tela cheia"],
            AddedOn = new DateOnly(2026, 12, 21),
            Docs = new ComponentDocs
            {
                Overview = "A CollectionView monta a grade, mas não abre a foto. O Estilizado arruma as fotos num mosaico; o Custom abre a foto em tela cheia numa página modal, com deslizar entre fotos e arrastar para fechar.",
                Properties =
                [
                    new("GridItemsLayout (CollectionView)", "Grade com Span colunas, virtualizada."),
                    new("LightboxPage(fotos, posição)", "Página modal que abre na foto tocada."),
                ],
                UseCases =
                [
                    "Fotos de um produto, de um imóvel ou de um evento.",
                    "Anexos de imagem numa conversa.",
                ],
                Limitations =
                [
                    "Com muitas fotos, a grade precisa ser virtualizada (CollectionView) e as miniaturas pequenas.",
                ],
            },
            Variants =
            [
                Base("gallery.base", "CollectionView com GridItemsLayout de três colunas.",
                    "Tocar numa foto só a seleciona: abrir em tela cheia fica por conta de quem usa."),
                new()
                {
                    Id = "gallery.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "Mosaico com uma foto grande, duas menores e \"+2\" no lugar das que faltam.",
                    Highlights =
                    [
                        "A primeira foto puxa o olhar; a última diz quantas faltam em vez de cortar a lista.",
                        "Cantos de 14 e fotos cortadas para encher (AspectFill).",
                        "A altura do mosaico vem da largura.",
                    ],
                    Snippets = [Xaml("Uso", "gallery.styled")],
                },
                new()
                {
                    Id = "gallery.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "LightboxPage: foto em tela cheia sobre o app, deslizar entre fotos, \"2 de 5\" e arrastar para baixo para fechar.",
                    Highlights =
                    [
                        "Abre como página modal, já na foto tocada; o voltar do sistema fecha.",
                        "Arrastar para baixo leva a foto junto e clareia o fundo: soltar depois do limite fecha.",
                        "No Windows, setas nas laterais passam as fotos (o CarouselView não desliza com o mouse).",
                        "Miniaturas quadradas pela largura: três colunas no celular, cinco com mais espaço.",
                    ],
                    Snippets =
                    [
                        Xaml("Uso", "gallery.custom"),
                        CSharp("Abrir a foto (Previews.cs)", "gallery.custom.code"),
                        CSharp("Controle (LightboxPage.cs)", "control.lightbox"),
                    ],
                },
            ],
        },
        new()
        {
            Id = "video",
            Name = "Player de vídeo",
            Icon = "Video24",
            Category = ComponentCategory.Display,
            Summary = "Vídeo do app, do aparelho ou de um link, com controles do design system.",
            Tags = ["vídeo", "player", "mediaelement", "youtube", "vimeo", "upload", "streaming"],
            AddedOn = new DateOnly(2026, 12, 21),
            Docs = new ComponentDocs
            {
                Overview = "O MediaElement do CommunityToolkit.Maui toca arquivos e endereços de vídeo com os controles do sistema. O Estilizado desliga esses controles e põe os do design system por cima; o Custom junta três origens: o vídeo do app, um vídeo do aparelho enviado e assistido em seguida, e links, inclusive do YouTube e do Vimeo, que abrem no player oficial embutido.",
                Properties =
                [
                    new("Source", "embed://arquivo (do app), FromFile (do aparelho) ou FromUri (endereço)."),
                    new("ShouldShowPlaybackControls", "Liga ou desliga os controles do sistema."),
                    new("Play / Pause / SeekTo", "Comandos do player; Position, Duration e CurrentState dizem o estado."),
                    new("Speed / ShouldLoopPlayback / Aspect", "Velocidade, repetir e encaixar ou preencher o quadro."),
                    new("ShouldMute / Volume / ShouldKeepScreenOn", "Som, volume e tela ligada enquanto toca."),
                    new("VideoLink.Parse", "Diz se um link é vídeo direto ou página do YouTube/Vimeo."),
                ],
                UseCases =
                [
                    "Vídeo de apresentação de um produto ou de uma aula.",
                    "Plataforma em que a pessoa envia o próprio vídeo e assiste em seguida.",
                    "Conteúdo hospedado no YouTube ou no Vimeo dentro do app.",
                ],
                Limitations =
                [
                    "Página do YouTube ou do Vimeo não é arquivo de vídeo: só toca no player oficial embutido, como os termos desses sites pedem.",
                    "O MediaElement não tem legendas, miniatura ao arrastar nem picture-in-picture.",
                    "Pacote CommunityToolkit.Maui.MediaElement 11: o último com .NET 10.",
                ],
            },
            Variants =
            [
                new()
                {
                    Id = "video.base",
                    Title = "Base MAUI",
                    Tier = VariantTier.Base,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "CommunityToolkit.Maui.MediaElement",
                    Summary = "MediaElement com os controles de cada sistema.",
                    Highlights =
                    [
                        "Toca, pausa e avança, cada sistema com o seu desenho e o seu tamanho de botão.",
                        "Nada conversa com o resto do app: cores, cantos e fonte são os do sistema.",
                    ],
                    Snippets = [Xaml("Uso", "video.base")],
                },
                new()
                {
                    Id = "video.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "CommunityToolkit.Maui.MediaElement",
                    Summary = "O mesmo MediaElement com os controles do design system por cima, iguais no Android e no Windows.",
                    Highlights =
                    [
                        "Voltar e avançar 10 s por botão e com dois toques nas laterais, como nos apps de celular.",
                        "Velocidade (0,5× a 2×), repetir, encaixar ou preencher, som e volume (na janela larga).",
                        "Tela cheia que deita a tela e esconde as barras do sistema; na volta, o vídeo segue do mesmo ponto.",
                        "Carregando, erro e tela sempre ligada enquanto toca; tocando, os controles somem em 2,5 s.",
                        "Sair do app pausa no Android: o som não segue sem um botão à vista para parar.",
                    ],
                    Snippets = [Xaml("Uso", "video.styled"), CSharp("Controles (VideoControls.cs)", "control.videocontrols"), CSharp("Pausar ao sair (SoundOff.cs)", "control.soundoff")],
                },
                new()
                {
                    Id = "video.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "Três origens num player: do app, do aparelho (enviado e assistido em seguida) e link, com YouTube e Vimeo embutidos.",
                    Highlights =
                    [
                        "Do aparelho: o vídeo escolhido passa pelo envio (o anel enche) e toca logo depois.",
                        "Link direto (.mp4, .m3u8) toca com os controles do design system.",
                        "YouTube e Vimeo abrem no player oficial embutido; do link fica só o ID, sem o rastreio do compartilhamento.",
                    ],
                    Snippets =
                    [
                        Xaml("Uso", "video.custom"),
                        CSharp("Origens e envio (Previews.cs)", "video.custom.code"),
                        CSharp("Reconhecer o link (Previews.cs)", "video.custom.link"),
                    ],
                },
            ],
        },
        new()
        {
            Id = "audio",
            Name = "Player de áudio",
            Icon = "MusicNote224",
            Category = ComponentCategory.Display,
            Summary = "Áudio com capa, posição, forma de onda e um mini player fixo.",
            Tags = ["áudio", "música", "podcast", "mensagem de voz", "forma de onda", "player", "mini player", "tocando agora", "fila"],
            AddedOn = new DateOnly(2026, 12, 21),
            Docs = new ComponentDocs
            {
                Overview = "O mesmo MediaElement toca áudio. O Base mostra os controles do sistema; o Estilizado esconde o player e desenha capa, posição e botões; o Custom traz o mini player \"Tocando agora\", uma barra fixa que vira o player inteiro, e a mensagem de voz com a forma de onda da própria faixa.",
                Properties =
                [
                    new("Speed (MediaElement)", "Velocidade de reprodução (0,75×, 1,5×, 2×)."),
                    new("LoadWavAsync (WaveformView)", "Lê o arquivo e calcula as barras da forma de onda."),
                    new("MetadataTitle / MetadataArtist (MediaElement)", "O que os controles de mídia do sistema mostram. Defina antes da Source."),
                    new("Moves / Dismissed (NowPlaying)", "Pede outra faixa e avisa que a pessoa fechou o player."),
                    new("Loops / Upcoming (PlayQueue)", "Repetir a fila e qual é a próxima faixa."),
                ],
                UseCases =
                [
                    "Mensagem de voz numa conversa.",
                    "Podcast, aula ou audiobook, com voltar e avançar 10 segundos.",
                    "Música ou rádio que continua enquanto a pessoa anda pelo app.",
                ],
                Limitations =
                [
                    "A forma de onda aqui lê WAV; para MP3 e AAC, as barras costumam vir prontas do servidor.",
                    "No Android, o som pausa quando se sai do app. Continuar tocando pede o serviço em primeiro plano do MediaElement, com notificação e permissões a mais, que este app não liga.",
                    "Num app de verdade, o MediaElement e o player ficam numa tela que não sai, para sobreviver à navegação.",
                ],
            },
            Variants =
            [
                new()
                {
                    Id = "audio.base",
                    Title = "Base MAUI",
                    Tier = VariantTier.Base,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "CommunityToolkit.Maui.MediaElement",
                    Summary = "MediaElement só com áudio e os controles do sistema.",
                    Highlights = ["Os controles ficam sobre um retângulo vazio, sem capa nem título."],
                    Snippets = [Xaml("Uso", "audio.base")],
                },
                new()
                {
                    Id = "audio.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "CommunityToolkit.Maui.MediaElement",
                    Summary = "Capa, título, barra de posição com os tempos, voltar/avançar 10 segundos, velocidade e repetir; e uma barra fina que assume quando o player sai de vista.",
                    Highlights =
                    [
                        "O MediaElement fica invisível e só toca; o resto é o design system.",
                        "Tempos em fonte mono: os números não dançam enquanto a faixa toca.",
                        "Voltar e avançar 10 segundos, o mais usado em áudio falado.",
                        "Velocidade (0,75× a 2×) e repetir acendem na cor de destaque quando ligados.",
                        "Ao rolar a página, o botão e a parte que está tocando continuam no alto.",
                        "Tocar numa parte da faixa pula para ela, e a de agora fica marcada.",
                    ],
                    Snippets =
                    [
                        Xaml("Uso", "audio.styled"),
                        CSharp("Ligação com o player (Previews.cs)", "audio.styled.code"),
                        Xaml("Barra que fica ao rolar", "audio.sticky"),
                        CSharp("Quando a barra aparece (Previews.cs)", "audio.sticky.code"),
                    ],
                },
                new()
                {
                    Id = "audio.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "Tocando agora: uma barra fixa que vira o player inteiro no ritmo do dedo; e a mensagem de voz com a forma de onda da própria faixa.",
                    Highlights =
                    [
                        "A capa, o título e o botão são os mesmos na barra e no player aberto: eles andam de um lugar ao outro.",
                        "Puxar para cima abre, para os lados troca de faixa e para baixo recolhe ou fecha.",
                        "Todo gesto tem um botão que faz o mesmo.",
                        "Depois de 3 segundos, o botão de voltar recomeça a faixa, como nos apps de música.",
                        "As barras são os picos lidos do arquivo, não um desenho genérico.",
                        "Tocar ou arrastar na onda pula até ali.",
                        "Velocidade 1×, 1,5×, 2× e 0,75×; tocando, o tempo mostra quanto falta.",
                    ],
                    Snippets =
                    [
                        Xaml("Tocando agora", "audio.nowplaying"),
                        CSharp("Lista e telas (Previews.cs)", "audio.nowplaying.code"),
                        CSharp("Controle (NowPlaying.cs)", "control.nowplaying"),
                        CSharp("Lugar das peças e gestos (PlayerSheet.cs)", "control.playersheet"),
                        CSharp("Fila (PlayQueue.cs)", "control.playqueue"),
                        CSharp("Ligação com o som (TrackPlayer.cs)", "control.trackplayer"),
                        CSharp("Tocar ou pausar, por dentro e por fora (PlayQueue.cs)", "control.playintent"),
                        CSharp("Capa (CoverArt.cs)", "control.coverart"),
                        CSharp("Pausar ao sair (SoundOff.cs)", "control.soundoff"),
                        CSharp("Barras de tocando (CoverArt.cs)", "control.playingbars"),
                        CSharp("Área que arrasta (DragSurface.cs)", "control.dragsurface"),
                        CSharp("Área que arrasta no Android", "control.dragsurface.android"),
                        Xaml("Mensagem de voz", "audio.custom"),
                        CSharp("Ler a faixa (Previews.cs)", "audio.custom.code"),
                        CSharp("Controle (WaveformView.cs)", "control.waveform"),
                    ],
                },
            ],
        },
        new()
        {
            Id = "mediacarousel",
            Name = "Carrossel de mídia",
            Icon = "SlideTransition24",
            Category = ComponentCategory.Display,
            Summary = "Fotos com texto por cima que passam sozinhas, no estilo dos stories.",
            Tags = ["carrossel", "stories", "autoplay", "banner", "fotos", "slides", "progresso"],
            AddedOn = new DateOnly(2026, 12, 22),
            Docs = new ComponentDocs
            {
                Overview = "O CarouselView mostra fotos com texto, mas não passa sozinho nem diz quanto falta para o próximo slide. O Estilizado acrescenta os dois, com traços de progresso e pausa ao tocar; o Custom é um story: toque nos lados, segurar para pausar e foto que se aproxima devagar.",
                Properties =
                [
                    new("StoryProgress.Count / Show(índice)", "Quantos traços e qual é o atual."),
                    new("StoryProgress.SlideDuration", "Quanto tempo cada slide fica na tela (5 segundos)."),
                    new("StoryProgress.Play / Pause / Completed", "Toca, pausa no ponto em que está e avisa o fim do slide."),
                    new("StoryView.Slides / IsPaused", "Os slides e a pausa pedida pela pessoa."),
                ],
                UseCases =
                [
                    "Destaques na abertura de um app de viagem, loja ou eventos.",
                    "Novidades em sequência, no formato de stories.",
                ],
                Limitations =
                [
                    "O que passa sozinho precisa de um jeito de pausar: não tire o botão.",
                    "Nunca ponha algo essencial só no terceiro slide: muita gente não chega lá.",
                    "O StoryView mantém todas as fotos montadas; para dezenas delas, use o CarouselView.",
                ],
            },
            Variants =
            [
                Base("mediacarousel.base", "CarouselView com foto e texto no template.",
                    "Não passa sozinho, e o texto claro depende da foto para ser lido."),
                new()
                {
                    Id = "mediacarousel.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "Passa sozinho com um traço de progresso por slide; tocar na foto pausa.",
                    Highlights =
                    [
                        "O traço enche em 5 segundos: dá para ver quanto falta e quantos slides há.",
                        "Tocar na foto ou no botão pausa; arrastar pausa enquanto o dedo está nela.",
                        "Degradê atrás do texto e dos traços: legível em qualquer foto.",
                        "Com \"reduzir movimento\" ligado, nada passa sozinho.",
                    ],
                    Snippets =
                    [
                        Xaml("Uso", "mediacarousel.styled"),
                        CSharp("Passar sozinho e pausar (Previews.cs)", "mediacarousel.styled.code"),
                        CSharp("Traços (StoryProgress.cs)", "control.storyprogress"),
                    ],
                },
                new()
                {
                    Id = "mediacarousel.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "StoryView: toque nos lados para trocar, segure para pausar e ver a foto sem o texto.",
                    Highlights =
                    [
                        "Toque à direita avança, à esquerda volta; deslizar também troca.",
                        "Segurar pausa e esconde o texto; soltar continua do mesmo ponto.",
                        "A foto se aproxima devagar, no ritmo do traço, e para junto com ele.",
                        "Anterior, Pausar e Próximo em botões, para mouse, teclado e leitor de tela.",
                    ],
                    Snippets =
                    [
                        Xaml("Uso", "mediacarousel.custom"),
                        CSharp("Controle (StoryView.cs)", "control.storyview"),
                        CSharp("Traços (StoryProgress.cs)", "control.storyprogress"),
                    ],
                },
            ],
        },
        new()
        {
            Id = "pdfviewer",
            Name = "Visualizador de PDF",
            Icon = "DocumentPdf24",
            Category = ComponentCategory.Display,
            Summary = "PDF dentro do app: três jeitos de ler, busca, links, senha e cópia com marca d'água.",
            Tags = ["pdf", "documento", "leitor", "zoom", "páginas", "miniaturas", "leitura noturna", "busca", "marca d'água", "senha", "imprimir", "baixar", "leitura obrigatória"],
            AddedOn = new DateOnly(2026, 12, 22),
            Docs = new ComponentDocs
            {
                Overview = "O MAUI não tem controle de PDF, mas o Android (PdfRenderer) e o Windows (Windows.Data.Pdf) já sabem desenhar as páginas. O PdfPages junta os dois numa só classe, sem biblioteca, internet ou WebView. O Base entrega o arquivo ao leitor do sistema; o Estilizado mostra uma página por vez; o Custom é um leitor em tela cheia. Só a cópia com marca d'água usa uma biblioteca, o PDFsharp 6.2.4 (MIT), para não perder o texto.",
                Properties =
                [
                    new("PdfPages.OpenAsync(caminho, senha)", "Abre o arquivo e lê o tamanho das páginas. Falha com PdfOpenException: mensagem pronta para a tela e NeedsPassword, que diz se vale pedir a senha."),
                    new("PdfPages.RenderAsync(página, largura, papel, marca)", "Desenha uma página com a largura em pixels, em papel branco, sépia ou noturno, com marca d'água se houver."),
                    new("PdfPages.SearchAsync / TextAsync / LinksAsync", "Busca, texto e links da página. Só no Android 15 ou mais novo (ReadsText)."),
                    new("PdfReaderPage(páginas, título, leitura, opções)", "Leitor em tela cheia. Closed devolve a página em que a leitura parou; Finished avisa que a leitura obrigatória foi concluída."),
                    new("PdfReaderOptions", "Start, Search, SinglePage (uma página por vez), InOrder com SecondsPerPage (leitura obrigatória) e Watermark."),
                    new("PdfExport.MarkAsync / DownloadAsync", "Gera a cópia com a marca d'água, com o texto ou em imagem, e abre o \"salvar como\" do sistema. KeepsText diz como ela saiu."),
                    new("PdfPrinter.Print", "Tela de impressão do Android."),
                ],
                UseCases =
                [
                    "Contratos, boletos e recibos que a pessoa confere sem sair do app.",
                    "Manuais, apostilas e guias para ler em mais de uma vez.",
                    "Termos, normas e treinamentos que precisam ser vistos até o fim, na ordem.",
                    "Cópias identificadas com o nome de quem baixou.",
                ],
                Limitations =
                [
                    "Busca, texto, leitura em voz alta e links precisam do Android 15 ou mais novo: antes dele, e no Windows, o leitor do sistema só desenha as páginas.",
                    "PDF com senha abre no Windows e no Android 15 ou mais novo.",
                    "Link interno só funciona quando o PDF o grava como ação GoTo; o Android ignora o destino solto (Dest).",
                    "A cópia que mantém o texto deixa a marca à parte no arquivo: num editor de PDF, ela pode ser retirada. Se isso importa, use a cópia em imagem.",
                    "PDF com senha ou com restrições não se deixa editar: a cópia dele sai em imagem. E a assinatura digital deixa de valer em qualquer cópia marcada.",
                    "A leitura obrigatória conta o tempo na página; não prova que a pessoa leu.",
                    "Sem seleção de trechos com o dedo, sem preencher formulários e sem anotações.",
                    "O papel noturno clareia também as fotos escuras.",
                    "Imprimir direto só no Android; no Windows, use Abrir em outro app.",
                    "No iOS e no Mac, seria preciso ligar o PDFKit ao PdfPages.",
                ],
            },
            Variants =
            [
                Base("pdf.base", "Launcher: o leitor instalado no aparelho abre o arquivo.",
                    "A pessoa sai do app, e sem leitor instalado nada abre.") with
                {
                    Snippets =
                    [
                        Xaml("Uso", "pdf.base"),
                        CSharp("Abrir (Previews.cs)", "pdf.base.code"),
                        CSharp("Copiar o PDF do app (Previews.cs)", "pdf.sample"),
                    ],
                },
                new()
                {
                    Id = "pdf.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "Uma página por vez, como folha sobre a mesa, com deslizar para virar e zoom.",
                    Highlights =
                    [
                        "Desenhada pelo próprio sistema, com o dobro da largura: nítida também ampliada.",
                        "Deslizar ou as setas viram a página; toque duplo amplia no ponto tocado.",
                        "Só toma o gesto para os lados: a página do app rola com o dedo em cima da folha.",
                        "Papel branco, sépia e noturno, tingido nos pixels: o texto continua nítido.",
                        "Compartilhar e, no Android, imprimir.",
                    ],
                    Snippets =
                    [
                        Xaml("Uso", "pdf.styled"),
                        CSharp("Abrir e virar a página (Previews.cs)", "pdf.styled.code"),
                        CSharp("Desenho das páginas (PdfPages.cs)", "control.pdfpages"),
                    ],
                },
                new()
                {
                    Id = "pdf.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "PdfReaderPage: leitor em tela cheia com três jeitos de ler, busca, links, senha e marca d'água.",
                    Highlights =
                    [
                        "Três jeitos de ler: rolagem contínua, uma página por vez e leitura obrigatória, em ordem e sem pular.",
                        "Marca d'água na diagonal ou repetida, com prévia na hora. A cópia mantém o texto, a busca e os links, ou vira imagem para a marca não sair.",
                        "Busca com os trechos destacados, links que funcionam, copiar e ouvir a página (Android 15 ou mais novo).",
                        "Pinça, toque duplo ou botões ampliam sem perder o ponto de leitura.",
                        "Miniaturas, marcadores, ir para a página e continuar de onde parou.",
                        "Papel branco, sépia ou noturno; a tela não apaga durante a leitura.",
                        "Abre PDF do aparelho e PDF com senha; compartilha, baixa, imprime e abre em outro app.",
                    ],
                    Snippets =
                    [
                        Xaml("Uso", "pdf.custom"),
                        CSharp("Abrir e continuar (Previews.cs)", "pdf.custom.code"),
                        CSharp("Leitor (PdfReaderPage.cs)", "control.pdfreader"),
                        CSharp("Busca e menu (PdfReaderPage.Tools.cs)", "control.pdfreader.tools"),
                        CSharp("Leitura obrigatória (PdfReaderPage.Order.cs)", "control.pdfreader.order"),
                        CSharp("Marca d'água e download (PdfExport.cs)", "control.pdfexport"),
                        CSharp("Marca no arquivo, sem refazer as páginas (PdfStamp.cs)", "control.pdfstamp"),
                        CSharp("Onde a marca vai (PdfMarkPlan.cs)", "control.pdfmarkplan"),
                        CSharp("Página e marcadores guardados (PdfReading.cs)", "control.pdfreading"),
                        CSharp("Impressão (PdfPrinter.cs)", "control.pdfprinter"),
                        CSharp("Desenho das páginas (PdfPages.cs)", "control.pdfpages"),
                    ],
                },
            ],
        },
        new()
        {
            Id = "docviewer",
            Name = "Visualizador de documentos",
            Icon = "DocumentText24",
            Category = ComponentCategory.Display,
            Summary = "Markdown, Word, código, JSON, planilha CSV, registro e texto, lidos dentro do app.",
            Tags = ["documento", "markdown", "word", "docx", "json", "csv", "código", "log", "texto", "leitor", "sumário", "busca", "diferenças", "papel", "ouvir"],
            AddedOn = new DateOnly(2026, 12, 22),
            Docs = new ComponentDocs
            {
                Overview = "O MAUI só mostra texto puro. Aqui cada tipo de arquivo vira a forma mais fácil de ler: Markdown e Word formatados, código com cores, JSON em árvore, CSV em tabela que ordena e registro com filtro. O Base usa o Label; o Estilizado leva o Label ao limite; o Custom é um leitor em tela cheia feito com controles do MAUI; o de biblioteca usa o Markdig numa WebView.",
                Properties =
                [
                    new("DocumentReaderPage.OpenAsync(navegação, caminho)", "Descobre o tipo do arquivo e abre o leitor certo, inclusive o de PDF."),
                    new("DocumentFile.OpenAsync(caminho)", "Lê o arquivo e resume: Kind, TypeName e Details (tempo de leitura, linhas ou colunas, e tamanho)."),
                    new("DocumentView.Markdown / Show(blocos, aparência)", "Desenha o documento em qualquer tela. LinkTapped e TasksChanged avisam dos toques."),
                    new("DocumentList(blocos, aparência)", "O mesmo documento em lista, para qualquer tamanho: só monta o que aparece, vai até um bloco (GoToBlockAsync) e pinta a busca (Mark)."),
                    new("MarkdownReader.Read / WordReader.Read", "Transformam o arquivo na mesma lista de blocos, em C# puro e com testes."),
                    new("DocLook(Size, Font, Spacing, Paper)", "Tamanho, tipo de letra, entrelinha e papel. Fica guardado entre uma leitura e outra."),
                    new("CodeBlock.Show(código, linguagem)", "Cores, números de linha, quebra (WrapLines) e copiar."),
                    new("JsonTree.Show(json, níveis abertos) / SetAll", "Árvore que abre ao toque; SetAll abre ou fecha tudo."),
                    new("CsvTable.Show(csv) / Filter(texto)", "Descobre o separador, alinha e ordena números; Filter deixa só as linhas com o texto."),
                    new("DiffView.Show(antes, depois)", "Compara duas versões por linha e por palavra."),
                ],
                UseCases =
                [
                    "Anexos que a pessoa confere sem sair do app.",
                    "Termos de uso, novidades da versão e artigos de ajuda escritos em Markdown.",
                    "Ferramentas internas que mostram registros, respostas de API e planilhas.",
                    "Revisão do que mudou entre duas versões de um texto.",
                ],
                Limitations =
                [
                    "Word: só .docx, e sem o que é de página (margens, colunas, cabeçalho, rodapé), sem fórmulas e sem gráficos. O .doc antigo não abre.",
                    "Planilha: só CSV e TSV, com as primeiras 200 linhas na tela. O Excel (.xlsx) abre em outro app.",
                    "O Markdown do Custom não interpreta HTML, listas de definição, fórmulas nem diagramas; o Markdig cobre mais.",
                    "Imagens de um Markdown do aparelho só aparecem se o endereço for da web ou de uma imagem do app.",
                    "As cores do código vêm de expressões simples, não de um compilador: casos raros saem sem cor.",
                    "O texto não pode ser selecionado com o dedo; o menu copia o documento inteiro.",
                    "Arquivos de texto acima de 2 MB mostram só o começo (na busca, o contador ganha um +).",
                    "A leitura em voz alta usa a voz instalada no aparelho.",
                ],
            },
            Variants =
            [
                Base("docviewer.base", "Label com o texto do arquivo, e o Launcher para o Word.",
                    "O Markdown aparece com os sinais, e o Word abre em outro app.") with
                {
                    Snippets = [Xaml("Uso", "docviewer.base"), CSharp("Ler e abrir (Previews.cs)", "docviewer.base.code")],
                },
                new()
                {
                    Id = "docviewer.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "O Label no limite: leitura ajustável, estilos no mesmo parágrafo, HTML e ler mais.",
                    Highlights =
                    [
                        "Tamanho, entrelinha, tipo de letra e alinhamento mudam ao vivo, inclusive justificado.",
                        "Vários estilos no mesmo parágrafo, com fundo, riscado e um trecho que responde ao toque.",
                        "TextType=\"Html\" formata títulos, listas e ênfase sem WebView.",
                        "Prévia de três linhas que abre com Ler mais.",
                    ],
                    Snippets = [Xaml("Uso", "docviewer.styled"), CSharp("Ajustes (Previews.cs)", "docviewer.styled.code")],
                },
                new()
                {
                    Id = "docviewer.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "Leitor em tela cheia que se ajusta ao tipo do arquivo, e cada peça dele para usar em qualquer tela.",
                    Highlights =
                    [
                        "Markdown e Word viram os mesmos blocos, desenhados com controles do MAUI, sem WebView nem biblioteca.",
                        "Tarefas que marcam ao toque, cinco tipos de aviso, tabelas com alinhamento e imagens com legenda.",
                        "Código com cores, números de linha parados ao rolar, quebra opcional e copiar.",
                        "JSON em árvore, planilha que ordena, registro com filtro e comparação entre versões.",
                        "Documento de qualquer tamanho: só o que está na tela fica montado, e a busca olha o texto inteiro.",
                        "Busca sem diferenciar acentos, sumário com a parte atual e volta ao ponto em que a leitura parou.",
                        "Tamanho, letra, entrelinha e papel (do app, branco, sépia ou noturno), guardados.",
                        "Leitura em voz alta que rola e marca o parágrafo; ver o original, copiar, compartilhar e baixar.",
                    ],
                    Snippets =
                    [
                        Xaml("Uso", "docviewer.custom"),
                        CSharp("Exemplos e lista de arquivos (Previews.cs)", "docviewer.custom.code"),
                        CSharp("Leitor (DocumentReaderPage.cs)", "control.documentreader"),
                        CSharp("Busca, sumário e papel (DocumentReaderPage.Tools.cs)", "control.documentreader.tools"),
                        CSharp("Documento longo em lista (DocumentList.cs)", "control.documentlist"),
                        CSharp("Documento dentro de uma tela (DocumentView.cs)", "control.documentview"),
                        CSharp("Desenho dos blocos (DocRenderer.cs)", "control.docrenderer"),
                        CSharp("Tipos de arquivo (DocumentFile.cs)", "control.documentfile"),
                        CSharp("Ler Markdown (MarkdownReader.cs)", "control.markdownreader"),
                        CSharp("Ler Word (WordReader.cs)", "control.wordreader"),
                        CSharp("Blocos (DocBlocks.cs)", "control.docblocks"),
                        CSharp("Aparência (DocLook.cs)", "control.doclook"),
                        CSharp("Trechos e busca (DocLook.cs)", "control.textpiece"),
                        CSharp("Bloco de código (CodeBlock.cs)", "control.codeblock"),
                        CSharp("Cores do código (CodeColors.cs)", "control.codecolors"),
                        CSharp("JSON em árvore (JsonTree.cs)", "control.jsontree"),
                        CSharp("Planilha (CsvTable.cs)", "control.csvtable"),
                        CSharp("Ler CSV (TextTools.cs)", "control.csvreader"),
                        CSharp("Registro (LogView.cs)", "control.logview"),
                        CSharp("O que mudou (DiffView.cs)", "control.diffview"),
                        CSharp("Comparar textos (TextTools.cs)", "control.linediff"),
                    ],
                },
                new()
                {
                    Id = "docviewer.markdig",
                    Title = "Markdig",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "Markdig",
                    Summary = "Markdown completo em HTML, numa WebView com as cores do tema.",
                    Highlights =
                    [
                        "Segue o CommonMark e liga extensões à parte: definições, abreviações, notas, figuras e emojis.",
                        "Comparação ao vivo entre o padrão e as extensões.",
                        "HTML do documento desligado e scripts proibidos: um arquivo de fora não executa nada no app.",
                        "Copiar ou baixar o HTML já com o estilo.",
                    ],
                    Snippets =
                    [
                        Xaml("Uso", "docviewer.markdig"),
                        CSharp("Converter e mostrar (MarkdigPreview.cs)", "docviewer.markdig.code"),
                        CSharp("Documento de exemplo (MarkdigPreview.cs)", "docviewer.markdig.sample"),
                    ],
                },
            ],
        },
        new()
        {
            Id = "camera",
            Name = "Câmera",
            Icon = "Camera24",
            Category = ComponentCategory.Display,
            Summary = "Foto e vídeo com a câmera do sistema ou com uma tela própria, com guias, filtros e revisão.",
            Tags = ["câmera", "foto", "vídeo", "selfie", "perfil", "documento", "vistoria", "carimbo", "filtro", "zoom", "flash", "galeria", "mediapicker", "cameraview"],
            AddedOn = new DateOnly(2026, 12, 23),
            Docs = new ComponentDocs
            {
                Overview = "Há dois caminhos. O MediaPicker, do próprio MAUI, abre o app de câmera do aparelho e devolve o arquivo: é o Base, e o Estilizado põe o design system em volta dele. O CameraView, do CommunityToolkit, mostra a imagem ao vivo dentro do app: o nível de biblioteca mostra cada comando dele, e o Custom faz com ele uma tela de câmera completa.",
                Properties =
                [
                    new("CameraPage.OpenAsync(navegação, opções)", "Abre a câmera em tela cheia e devolve as capturas; lista vazia quando a pessoa desiste."),
                    new("CameraOptions", "Photo e Video, Front, Guide (Document ou Portrait), MaxShots, MaxVideo, Stamp e Hint."),
                    new("CameraShot", "O arquivo, o tamanho e a duração. SaveToGalleryAsync copia para a galeria."),
                    new("PhotoLab.DevelopAsync / FinishAsync", "Desvira, corta, espelha, aplica filtro, giro e carimbo, fora da tela."),
                    new("CameraDevice.RequestAsync(som)", "Pede a câmera e, só para vídeo, o microfone."),
                    new("CameraDevice.FocusAsync / SetExposureAsync", "Foco no ponto tocado e claridade (Android)."),
                    new("MediaPickerOptions", "MaximumWidth, CompressionQuality, RotateImage, PreserveMetaData e SelectionLimit."),
                    new("CameraView (Toolkit)", "SelectedCamera, ZoomFactor, CameraFlashMode, IsTorchOn, ImageCaptureResolution e SetExtensionMode."),
                ],
                UseCases =
                [
                    "Foto do perfil, com guia e recorte prontos.",
                    "Documento ou cartão enviado num cadastro.",
                    "Vistoria e entrega, com data e hora gravadas na foto.",
                    "Anúncio com várias fotos seguidas.",
                    "Vídeo curto com limite de tempo.",
                ],
                Limitations =
                [
                    "O CameraView sempre grava vídeo com som: sem o microfone liberado, não há vídeo.",
                    "O vídeo sai no enquadramento da câmera, que pode ser um pouco diferente do que a tela mostra, e sem filtro nem carimbo.",
                    "Foco no toque, claridade e modos do fabricante só existem no Android; no Windows, o Toolkit não dá acesso a eles.",
                    "O recorte do documento é pela moldura: não há detecção automática das bordas nem correção de perspectiva.",
                    "O carimbo usa o relógio do aparelho, que a pessoa pode mudar: não serve de prova.",
                    "Não há pausa na gravação, câmera lenta, foto em RAW nem botão de volume como disparador.",
                    "Salvar direto na galeria, sem perguntar, só a partir do Android 10; antes disso e no Windows, abre o \"salvar como\".",
                    "Pacote CommunityToolkit.Maui.Camera 7: o último com .NET 10.",
                ],
            },
            Variants =
            [
                Base("camera.base", "MediaPicker: a câmera e a galeria do sistema.",
                    "Abre outro app, e a tela dele não muda.") with
                {
                    Snippets = [Xaml("Uso", "camera.base"), CSharp("Abrir e ler o arquivo (Previews.cs)", "camera.base.code")],
                },
                new()
                {
                    Id = "camera.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "O mesmo MediaPicker em três usos: foto do perfil, fotos de um anúncio e foto reduzida para enviar.",
                    Highlights =
                    [
                        "Uma pergunta só, câmera ou galeria, e \"Remover foto\" quando já existe uma.",
                        "Grade com vagas: o limite do seletor acompanha quantas ainda cabem.",
                        "Reduzir, comprimir, desvirar e tirar o local da foto são opções do próprio MediaPicker.",
                        "Sem permissão, leva aos ajustes; sem câmera, oferece a galeria.",
                    ],
                    Snippets = [Xaml("Uso", "camera.styled"), CSharp("Opções e escolha (Previews.cs)", "camera.styled.code")],
                },
                new()
                {
                    Id = "camera.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    PackageId = "CommunityToolkit.Maui.Camera",
                    Summary = "Tela de câmera completa sobre o CameraView, com seis usos prontos.",
                    Highlights =
                    [
                        "Zoom por pinça e por atalhos, foco no toque com ajuste de claridade, flash e lanterna.",
                        "Temporizador de 3 ou 10 s, grade com nível que acende quando o aparelho está reto e três proporções.",
                        "Guias de documento e de rosto: a foto já sai cortada nelas.",
                        "Revisão com sete filtros, vistos na própria foto, e giro.",
                        "Vídeo com limite: o anel do disparador mostra quanto falta.",
                        "Selfie sem flash usa a tela branca como luz e sai espelhada, como a pessoa se viu.",
                        "A foto é regravada sem os dados escondidos, como o local.",
                    ],
                    Snippets =
                    [
                        Xaml("Uso", "camera.custom"),
                        CSharp("Os seis usos (Previews.cs)", "camera.custom.code"),
                        CSharp("Tela da câmera (CameraPage.cs)", "control.camerapage"),
                        CSharp("Revisão (CameraPage.Review.cs)", "control.camerareview"),
                        CSharp("Grade, nível e guias (CameraOverlay.cs)", "control.cameraoverlay"),
                        CSharp("Disparador (ShutterButton.cs)", "control.shutter"),
                        CSharp("Corte, filtros e carimbo (PhotoLab.cs)", "control.photolab"),
                        CSharp("Contas do enquadramento (PhotoFrames.cs)", "control.photoframes"),
                        CSharp("Permissão, foco e modos (CameraDevice.cs)", "control.cameradevice"),
                        CSharp("Arquivo e galeria (CameraShot.cs)", "control.camerashot"),
                    ],
                },
                new()
                {
                    Id = "camera.toolkit",
                    Title = "CommunityToolkit",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "CommunityToolkit.Maui.Camera",
                    Summary = "O CameraView com cada propriedade à vista: câmera, zoom, flash, lanterna, tamanho e modos.",
                    Highlights =
                    [
                        "Imagem ao vivo dentro da página, com o canto arredondado.",
                        "Cada câmera informa os próprios limites de zoom, flash e tamanhos.",
                        "Comandos prontos para ligar a um botão no XAML.",
                        "Noite, retrato e HDR, quando o fabricante oferece a outros apps.",
                    ],
                    Snippets =
                    [
                        Xaml("CameraView", "camera.toolkit.view"),
                        Xaml("Controles", "camera.toolkit"),
                        CSharp("Ligação (Previews.cs)", "camera.toolkit.code"),
                    ],
                },
            ],
        },
        new()
        {
            Id = "barcode",
            Name = "Leitor de código",
            Icon = "ScanQrCode24",
            Category = ComponentCategory.Display,
            Summary = "Lê e cria QR Code e código de barras, e entende o que há dentro: link, Wi-Fi, Pix, boleto e mais.",
            Tags = ["qr", "qrcode", "barras", "código", "leitor", "scanner", "boleto", "pix", "wifi", "ean", "nota fiscal", "estoque", "bilhete", "câmera", "gerador", "zxing"],
            AddedOn = new DateOnly(2026, 12, 23),
            Docs = new ComponentDocs
            {
                Overview = "Ler um código tem duas partes: achar o desenho na imagem e entender o texto que ele guarda. O ZXing.Net faz a primeira em C# puro, sem internet. A segunda é do app: o CodeContent reconhece quinze tipos de conteúdo, confere os dígitos e avisa quando um link é estranho. O Estilizado lê de uma foto, o Custom lê ao vivo sobre o CameraView e também cria códigos, e o nível de biblioteca usa o controle pronto do ZXing.Net.Maui.",
                Properties =
                [
                    new("CodeScannerPage.OpenAsync(navegação, opções)", "Abre o leitor em tela cheia e devolve os códigos aceitos; lista vazia quando a pessoa desiste."),
                    new("ScanOptions", "Formats, Long, Continuous, Counting, Choose, Hint e Check, a regra do app para aceitar, repetir ou recusar."),
                    new("CodeImage.ReadAsync(imagem)", "Lê os códigos de uma foto ou de um print."),
                    new("CodeReader.Read(quadro, todos)", "O leitor puro: recebe só o brilho dos pontos e devolve texto, tipo e posição."),
                    new("CodeContent.Read(texto, hoje)", "O tipo, o principal, os detalhes, o que copiar e um aviso."),
                    new("CodeWriter", "Wifi, Contact, Event e Pix montam o texto; Encode devolve os quadradinhos."),
                    new("CodeArt.Png(código, aparência)", "O desenho com pontos, cor, degradê e marca no centro."),
                    new("CameraBarcodeReaderView (ZXing.Net.Maui)", "Options, IsDetecting, IsTorchOn, ZoomFactor, CameraLocation e BarcodesDetected."),
                    new("BarcodeGeneratorView (ZXing.Net.Maui)", "Format, Value, ForegroundColor, BackgroundColor, BarcodeMargin e CharacterSet."),
                ],
                UseCases =
                [
                    "Pagar com Pix ou boleto sem digitar.",
                    "Contar estoque ou conferir uma entrega.",
                    "Entrada de evento, com bilhete já usado recusado na hora.",
                    "Entrar no Wi-Fi ou salvar um contato.",
                    "Compartilhar um link, uma rede ou uma chave Pix num QR com a cara do app.",
                ],
                Limitations =
                [
                    "O leitor não paga nada: Pix e boleto são conferidos e copiados para o app do banco.",
                    "A conferência acha números trocados, não golpes: confira sempre quem recebe.",
                    "O nome do produto não vem no código de barras; ele precisa de um cadastro.",
                    "Código muito torto, amassado ou com reflexo pode não ser lido: há a lanterna, o zoom e a digitação.",
                    "No Windows, o Toolkit não entrega os quadros da câmera: o Custom tira uma foto atrás da outra, e a leitura demora um pouco mais.",
                    "Adicionar a rede Wi-Fi com um toque só a partir do Android 11; nos outros, copia a senha.",
                    "MaxiCode, códigos dos correios e GS1 separado em campos ficaram de fora: são de uso industrial.",
                    "A marca no centro cobre parte do QR; ele usa a correção mais alta, que o deixa mais denso.",
                ],
            },
            Variants =
            [
                Base("barcode.base", "Entry recebendo o leitor de mesa, que funciona como teclado.",
                    "Sem câmera, sem permissão e sem biblioteca.") with
                {
                    Snippets = [Xaml("Uso", "barcode.base"), CSharp("Enter e conferência (Previews.cs)", "barcode.base.code")],
                },
                new()
                {
                    Id = "barcode.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    PackageId = "ZXing.Net",
                    Summary = "Lê de uma foto ou da galeria e mostra um cartão com o que há no código, e o boleto digitado com conferência.",
                    Highlights =
                    [
                        "Seis imagens de exemplo para ver o resultado sem precisar de um código por perto.",
                        "O cartão muda com o conteúdo: abrir o site, salvar o contato, copiar a linha digitável.",
                        "Avisa de link encurtado, sem conexão segura ou que esconde o site de verdade.",
                        "O campo do boleto diz valor e vencimento, ou que há um número trocado.",
                    ],
                    Snippets =
                    [
                        Xaml("Uso", "barcode.styled"),
                        CSharp("Escolher e ler (Previews.cs)", "barcode.styled.code"),
                        CSharp("Conferir o boleto (Previews.cs)", "barcode.styled.boleto"),
                        CSharp("Ler de uma imagem (CodeImage.cs)", "control.codeimage"),
                        CSharp("Cartão de resultado (CodeResultView.cs)", "control.coderesult"),
                        CSharp("Ações de cada tipo (CodeResultView.cs)", "control.codeactions"),
                    ],
                },
                new()
                {
                    Id = "barcode.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    PackageId = "ZXing.Net",
                    Summary = "Leitor ao vivo com seis usos prontos e gerador de códigos com aparência própria.",
                    Highlights =
                    [
                        "Os cantos da guia correm até o código achado.",
                        "Cada uso tem a sua regra: aceita, avisa que já passou ou recusa e diz por quê, com cor, ícone e texto.",
                        "Contagem contínua: o mesmo código só conta de novo depois de sair da imagem.",
                        "Vários códigos na mesma imagem, numerados, para tocar no certo.",
                        "Sem câmera, lê de uma imagem ou deixa digitar.",
                        "O gerador faz link, Wi-Fi, contato, Pix, evento e produto, com pontos, cor e marca.",
                        "Cada desenho é lido de volta: se não der para ler, ou o contraste for baixo, ele avisa.",
                    ],
                    Snippets =
                    [
                        Xaml("Uso", "barcode.custom"),
                        Xaml("Gerador", "barcode.custom.maker"),
                        CSharp("Os seis usos (Previews.cs)", "barcode.custom.code"),
                        CSharp("Tipos e cores do gerador (Previews.cs)", "barcode.custom.kinds"),
                        CSharp("Conferir o desenho (Previews.cs)", "barcode.custom.check"),
                        CSharp("Tela do leitor (CodeScannerPage.cs)", "control.codescannerpage"),
                        CSharp("Guia e marcações (ScanOverlay.cs)", "control.scanoverlay"),
                        CSharp("Quadros da câmera (CodeWatcher.cs)", "control.codewatcher"),
                        CSharp("Achar o código (CodeReader.cs)", "control.codereader"),
                        CSharp("Não contar duas vezes (ScanGate.cs)", "control.scangate"),
                        CSharp("Entender o conteúdo (CodeContent.cs)", "control.codecontent"),
                        CSharp("Dígitos de conferência (CodeDigits.cs)", "control.codedigits"),
                        CSharp("Montar o código (CodeWriter.cs)", "control.codewriter"),
                        CSharp("Desenhar o código (CodeArt.cs)", "control.codeart"),
                    ],
                },
                new()
                {
                    Id = "barcode.zxing",
                    Title = "ZXing.Net.Maui",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "ZXing.Net.Maui.Controls",
                    Summary = "CameraBarcodeReaderView e BarcodeGeneratorView com cada opção à vista.",
                    Highlights =
                    [
                        "Câmera e leitura num controle só, dentro da página.",
                        "Tipos, vários por quadro, insistência, inversão e giro mudam com a câmera ligada.",
                        "O gerador é uma view: basta o Value e o Format.",
                        "Também grava em PNG e lê de um arquivo, sem nada na tela.",
                    ],
                    Snippets =
                    [
                        Xaml("Leitor", "barcode.zxing.view"),
                        Xaml("Controles", "barcode.zxing"),
                        CSharp("Ligação e opções (ZXingPreview.cs)", "barcode.zxing.code"),
                        CSharp("Gerar, gravar e ler (ZXingPreview.cs)", "barcode.zxing.maker"),
                    ],
                },
            ],
        },
        new()
        {
            Id = "lottie",
            Name = "Animação Lottie",
            Icon = "Wand24",
            Category = ComponentCategory.Display,
            Summary = "Animação vetorial de um arquivo, que toca por trechos, segue o dedo e usa as cores do tema.",
            Tags = ["lottie", "skottie", "animação", "vetorial", "after effects", "bodymovin", "json", "dotlottie", "motion", "carregando", "sucesso", "curtir"],
            AddedOn = new DateOnly(2026, 12, 29),
            Docs = new ComponentDocs
            {
                Overview = "Lottie é uma animação em JSON, exportada do After Effects ou de editores como o LottieFiles. É vetorial: cabe em poucos KB e não perde nitidez em nenhum tamanho. O SkiaSharp.Skottie lê o arquivo e desenha o instante pedido. O LottieView, feito aqui sobre ele, cuida do resto: tocar, repetir, escolher o trecho, mudar a cor e parar fora da tela.",
                Properties =
                [
                    new("Animation.CreateBuilder, TryCreate (Skottie)", "Leem o JSON de um SKData, de um arquivo ou de um Stream."),
                    new("Animation.SeekFrameTime, SeekFrame, Seek (Skottie)", "Vão até um instante em segundos, em quadros ou de 0 a 1."),
                    new("Animation.Render (Skottie)", "Desenha o instante atual num retângulo do SKCanvas. Não guarda a proporção."),
                    new("Animation.Duration, Fps, Size, Version (Skottie)", "O que o arquivo informa."),
                    new("AnimationBuilder.SetFontManager, SetResourceProvider, Stats (Skottie)", "Fonte dos textos, imagens embutidas e quanto custou ler."),
                    new("Source, AutoPlay (LottieView)", "O arquivo de Resources/Raw, e se começa sozinha."),
                    new("PlayAsync (LottieView)", "Toca um trecho pelo nome e avisa quando ele acaba."),
                    new("Speed, Repeat (LottieView)", "Velocidade, inclusive de trás para a frente, e uma vez, sem parar ou vai e volta."),
                    new("Progress (LottieView)", "Posição de 0 a 1, para ligar ao dedo ou à rolagem."),
                    new("UsesThemeColors (LottieView)", "Usa as chaves do tema nas cores que o arquivo marcou com \"tema:\"."),
                ],
                UseCases =
                [
                    "Confirmação de envio, pagamento ou cadastro.",
                    "Ícone que muda de estado: curtir, tocar e pausar.",
                    "Ilustração de tela vazia ou de boas-vindas.",
                    "Animação que segue a rolagem ou o arrasto.",
                ],
                Limitations =
                [
                    "O Skottie não lê tudo do After Effects: expressões e parte dos efeitos ficam de fora. Confira o arquivo antes de usar.",
                    "Ele também não troca cores depois de ler. O LottieView muda o JSON antes, só no que tem o nome marcado, e lê de novo a cada troca de tema.",
                    "No Android, o Animation.Parse e o TryParse, que recebem o JSON como texto, derrubam o app (SkiaSharp 3.119.4). Passe os bytes, num SKData.",
                    "Os marcadores não vêm pelo Skottie: são lidos do JSON.",
                    "Do .lottie, só a primeira animação é lida, sem as imagens, os temas e a interação do pacote.",
                    "Cada quadro é desenhado pelo processador (SKCanvasView). Várias animações grandes ao mesmo tempo pesam.",
                    "O controle pronto do SkiaSharp.Extended, o SKLottieView, ficou de fora: a versão publicada só tem .NET 9.",
                    "Com \"reduzir movimento\" ligado, o LottieView mostra o quadro final do que tocaria uma vez, e fica parado no que se repete.",
                    "As animações de exemplo foram feitas para este catálogo.",
                ],
            },
            Variants =
            [
                new()
                {
                    Id = "lottie.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "LottieView: arrastar a cena, trechos com nome, liga e desliga, velocidade e cores do tema.",
                    Highlights =
                    [
                        "O dedo leva o sol: a posição da animação segue o arrasto.",
                        "Um arquivo só mostra carregando, certo e errado, sem corte entre eles.",
                        "O botão de tocar é outra animação, que volta de trás para a frente.",
                        "As cores acompanham o tema na hora.",
                        "Respeita o \"reduzir movimento\" do sistema e para fora da tela.",
                    ],
                    Snippets =
                    [
                        Xaml("Arrastar, velocidade e repetição", "lottie.scene"),
                        CSharp("Arrastar e tocar (Previews.cs)", "lottie.scene.code"),
                        Xaml("Três momentos", "lottie.send"),
                        CSharp("Enviar (Previews.cs)", "lottie.send.code"),
                        Xaml("Liga e desliga", "lottie.like"),
                        CSharp("Curtir (Previews.cs)", "lottie.like.code"),
                        Xaml("Cores do tema", "lottie.theme"),
                        CSharp("Controle (LottieView.cs)", "control.lottie"),
                        CSharp("Leitura (LottieReader.cs)", "lottie.reader"),
                        CSharp("Relógio (LottieClock.cs)", "lottie.clock"),
                        CSharp("Arquivo e trechos (LottieFile.cs)", "lottie.file"),
                        CSharp("Troca de cores (LottieFile.cs)", "lottie.tint"),
                    ],
                },
                new()
                {
                    Id = "lottie.skottie",
                    Title = "Skottie",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "SkiaSharp.Skottie",
                    Summary = "O leitor do SkiaSharp, direto numa SKCanvasView, com um arquivo seu se quiser.",
                    Highlights =
                    [
                        "Três chamadas bastam: ler, ir até o instante e desenhar.",
                        "Mostra duração, tamanho, camadas e o tempo de leitura do arquivo.",
                        "Abre um .json ou um .lottie do aparelho.",
                    ],
                    Snippets = [Xaml("Uso", "lottie.skottie"), CSharp("Leitura (LottieReader.cs)", "lottie.reader"), CSharp("Relógio e desenho (Previews.cs)", "lottie.skottie.code"), CSharp("Arquivo e trechos (LottieFile.cs)", "lottie.file")],
                },
            ],
        },
    ];
}
