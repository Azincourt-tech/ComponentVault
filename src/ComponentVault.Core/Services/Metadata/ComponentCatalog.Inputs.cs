using ComponentVault.Core.Models;

namespace ComponentVault.Core.Services.Metadata;

internal static partial class ComponentCatalog
{
    private static IEnumerable<ComponentItem> Inputs() =>
    [
        new()
        {
            Id = "entry",
            Name = "Entry",
            Icon = "TextField24",
            Category = ComponentCategory.Inputs,
            Summary = "Campo de texto de uma linha, com rótulo, dica e validação.",
            Tags = ["input", "campo", "texto", "formulário", "validação", "senha"],
            AddedOn = new DateOnly(2026, 11, 12),
            Docs = new ComponentDocs
            {
                Overview = "O Entry captura texto de uma linha. Sozinho, ele não tem rótulo, dica nem estado de erro: a versão estilizada o põe num controle com essas peças e altura mínima de 48 px.",
                Properties =
                [
                    new("Text (TwoWay)", "Valor digitado."),
                    new("Placeholder", "Exemplo de formato. Nunca substitui o rótulo."),
                    new("Keyboard", "Teclado virtual: Email, Numeric, Telephone..."),
                    new("ReturnType / ReturnCommand", "Tecla de confirmação e a ação disparada."),
                ],
                UseCases = ["Formulários de cadastro e login.", "Busca em tempo real."],
                Limitations =
                [
                    "A borda nativa difere entre Android (sublinhado) e Windows (caixa); o Estilizado tira essa borda e desenha a própria.",
                    "Não existe estado de erro nativo: ele precisa vir da ViewModel.",
                ],
            },
            Variants =
            [
                Base("entry.base", "Entry puro, com placeholder e teclados diferentes."),
                new()
                {
                    Id = "entry.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "VaultTextField num formulário real: rótulo acima, validação no envio, limpar e busca.",
                    Highlights =
                    [
                        "Rótulo sempre visível acima; o placeholder só sugere o formato.",
                        "Confere no envio, e não a cada tecla; depois de um erro, confere de novo ao digitar, e o aviso some assim que o campo é corrigido.",
                        "Cada erro aparece embaixo do próprio campo, e uma linha de status resume o resultado.",
                        "Foco com anel de 2 px na cor de destaque e botão de limpar que só aparece com texto.",
                    ],
                    Snippets = [Xaml("Uso", "entry.styled"), Xaml("Controle (VaultTextField.xaml)", "control.textfield")],
                },
                new()
                {
                    Id = "entry.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "Rótulo flutuante feito à mão: sobe e vira o título do campo ao focar ou preencher.",
                    Highlights =
                    [
                        "O rótulo nunca some como um placeholder: o campo continua dizendo o que é.",
                        "No erro, a moldura e o rótulo ficam vermelhos e o campo sacode de leve.",
                        "Tocar em qualquer ponto da moldura dá o foco ao campo, inclusive sobre o rótulo.",
                    ],
                    Snippets = [Xaml("Uso", "entry.custom"), CSharp("Controle (FloatingField.cs)", "control.floatingfield")],
                },
                new()
                {
                    Id = "entry.uranium",
                    Title = "UraniumUI",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "UraniumUI.Material",
                    Summary = "TextField Material com rótulo flutuante e botão de limpar.",
                    Highlights =
                    [
                        "Rótulo flutuante: economiza altura em formulários longos.",
                        "Botão de limpar (AllowClear) por propriedade, e um estilo só para as cores e a letra de todos os campos.",
                    ],
                    Snippets = [Xaml("Uso", "entry.uranium"), Xaml("Estilo do campo (UraniumFields.xaml)", "styles.uraniumfield")],
                },
                new()
                {
                    Id = "entry.syncfusion",
                    Title = "Syncfusion Toolkit",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.Syncfusion,
                    PackageId = "Syncfusion.Maui.Toolkit",
                    Summary = "SfTextInputLayout com rótulo flutuante, ajuda, erro, contador e olho da senha.",
                    Highlights =
                    [
                        "O rótulo fica dentro do campo vazio e sobe para a borda ao focar.",
                        "Ajuda e erro no mesmo lugar: a mensagem de erro substitui a ajuda.",
                        "Olho da senha e contador de caracteres sem código.",
                        "Estilos Outlined, Filled e None com o mesmo XAML.",
                    ],
                    Snippets = [Xaml("Uso", "entry.syncfusion")],
                },
            ],
        },
        new()
        {
            Id = "editor",
            Name = "Editor",
            Icon = "TextEditStyle24",
            Category = ComponentCategory.Inputs,
            Summary = "Texto de várias linhas que cresce com o conteúdo.",
            Tags = ["multilinha", "textarea", "comentário", "contador", "limite"],
            AddedOn = new DateOnly(2026, 11, 21),
            Docs = new ComponentDocs
            {
                Overview = "O Editor é o campo de várias linhas do MAUI. Com AutoSize=\"TextChanges\" ele cresce conforme o texto; o Estilizado limita essa altura e mostra quanto falta para o limite.",
                Properties =
                [
                    new("AutoSize", "TextChanges faz o Editor crescer com o conteúdo."),
                    new("MaxLength", "Limite de caracteres aceito."),
                    new("MinimumHeightRequest / MaximumHeightRequest", "Faixa de altura antes de começar a rolar."),
                ],
                UseCases = ["Descrições, comentários e observações."],
                Limitations = ["Sem altura definida, o Editor encolhe para uma linha em alguns layouts."],
            },
            Variants =
            [
                Base("editor.base", "Editor com altura fixa e com AutoSize."),
                new()
                {
                    Id = "editor.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "Editor na moldura do design system, com crescimento limitado e contador de caracteres.",
                    Highlights =
                    [
                        "Começa com 3 linhas e cresce até umas 8; depois rola, para o formulário não pular.",
                        "O contador começa neutro, vira aviso em 90% e erro no limite.",
                        "O leitor de tela anuncia quantos caracteres restam, e não a fração.",
                    ],
                    Snippets = [Xaml("Uso", "editor.styled")],
                },
                new()
                {
                    Id = "editor.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "Editor de Markdown com prévia montada com Labels, sem WebView.",
                    Highlights =
                    [
                        "Escrever e Prévia na mesma área, com a pílula deslizante e uma transição curta.",
                        "Títulos, listas, citação, bloco de código, negrito, itálico, código e links.",
                        "A prévia usa as fontes e os tokens do app, e por isso acompanha os três temas.",
                        "Contagem de palavras e tempo de leitura ao lado das abas.",
                    ],
                    Snippets = [Xaml("Uso", "editor.custom"), CSharp("Controle (MarkdownView.cs)", "control.markdownview")],
                },
            ],
        },
        new()
        {
            Id = "searchbar",
            Name = "SearchBar",
            Icon = "Search24",
            Category = ComponentCategory.Inputs,
            Summary = "Busca com sugestões filtradas enquanto se digita.",
            Tags = ["busca", "pesquisa", "filtro", "sugestões", "autocomplete"],
            AddedOn = new DateOnly(2026, 11, 22),
            Docs = new ComponentDocs
            {
                Overview = "O SearchBar nativo traz ícone e botão de limpar, mas a lista de sugestões fica por conta do app. O Estilizado usa o VaultTextField e filtra uma lista enquanto se digita.",
                Properties =
                [
                    new("Text / TextChanged", "Termo atual; filtra a cada alteração."),
                    new("SearchButtonPressed / SearchCommand", "Confirmação explícita (tecla Enter)."),
                    new("Placeholder", "Diga o que dá para buscar."),
                ],
                UseCases = ["Encontrar um item numa lista conhecida.", "Atalho para telas e comandos."],
                Limitations = ["Em listas grandes, filtre na ViewModel com uma pequena espera (debounce), para a digitação não travar."],
            },
            Variants =
            [
                Base("searchbar.base", "SearchBar nativo, buscando ao pressionar Enter."),
                new()
                {
                    Id = "searchbar.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "Busca com recentes, resultados filtrados e trecho encontrado em destaque.",
                    Highlights =
                    [
                        "Sem texto, mostra as buscas recentes em vez de uma lista vazia.",
                        "O trecho encontrado aparece em negrito, para conferir o resultado num relance.",
                        "Ignora maiúsculas e acentos ao comparar.",
                        "Sem resultado, repete o termo buscado e sugere o que tentar.",
                    ],
                    Snippets = [Xaml("Uso", "searchbar.styled")],
                },
                new()
                {
                    Id = "searchbar.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "Busca recolhida numa lupa que se expande sobre o título, com sugestões em cascata.",
                    Highlights =
                    [
                        "Ocupa só um botão até ser chamada; abre na largura toda em 280 ms.",
                        "Sem texto, mostra sugestões; ao digitar, até cinco resultados, com o trecho em destaque.",
                        "Ignora acentos e maiúsculas (\"icone\" acha \"Ícones\").",
                        "Enter abre o primeiro resultado; o X desfaz a animação e fecha a busca.",
                    ],
                    Snippets = [Xaml("Uso", "searchbar.custom"), CSharp("Controle (ExpandingSearch.cs)", "control.expandingsearch")],
                },
                new()
                {
                    Id = "searchbar.uranium",
                    Title = "UraniumUI",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "UraniumUI.Material",
                    Summary = "AutoCompleteTextField: campo Material com sugestões do catálogo enquanto se digita.",
                    Highlights =
                    [
                        "A lista de sugestões abre a partir da primeira letra (Threshold) e filtra a cada tecla.",
                        "Escolher uma sugestão preenche o campo; o rótulo flutua para a borda.",
                        "Ícone de busca e botão de limpar no próprio campo.",
                    ],
                    Snippets = [Xaml("Uso", "searchbar.uranium"), Xaml("Estilo do campo (UraniumFields.xaml)", "styles.uraniumfield")],
                },
            ],
        },
        new()
        {
            Id = "speech",
            Name = "Fala para texto",
            Icon = "Mic24",
            Category = ComponentCategory.Inputs,
            Summary = "Falar em vez de digitar: busca, ditado, reserva e comandos por voz.",
            Tags = ["voz", "fala", "microfone", "ditado", "speech to text", "busca por voz", "comando", "acessibilidade"],
            AddedOn = new DateOnly(2026, 12, 24),
            Docs = new ComponentDocs
            {
                Overview = "O MAUI não tem reconhecimento de fala. O CommunityToolkit.Maui traz o SpeechToText, que usa o serviço do sistema, e o OfflineSpeechToText, que não manda o áudio para fora do aparelho. O Custom fala direto com o Android e o Windows para ter o que o Toolkit não repassa: o volume da voz, os outros palpites e a lista de palavras esperadas.",
                Properties =
                [
                    new("StartListenAsync / StopListenAsync (Toolkit)", "Começa e termina. No Android, o começo precisa ser na thread da tela, e o texto ainda chega depois de parar."),
                    new("RecognitionResultUpdated (Toolkit)", "O texto enquanto a pessoa fala: a frase inteira no Android, só o pedaço novo no Windows."),
                    new("RecognitionResultCompleted (Toolkit)", "O texto final ou o erro."),
                    new("SpeechToTextOptions (Toolkit)", "Idioma, texto enquanto fala e quanto silêncio encerra."),
                    new("RequestPermissions (Toolkit)", "Pede o microfone. Chame quando a pessoa tocar nele, e não ao abrir a tela."),
                    new("Toggle / Cancel / KeepsListening (VoiceEar)", "Ouvir ou terminar, desistir, e continuar ouvindo de uma frase para a outra."),
                    new("Hearing / Heard / Level (VoiceEar)", "O texto provisório, a frase pronta com os palpites e o volume da voz."),
                    new("recording (SystemEngine)", "Uma gravação no lugar do microfone, com o mesmo resultado."),
                    new("Trouble (VoiceEar)", "Por que não deu para ouvir, com a frase e o botão certos para cada motivo."),
                ],
                UseCases =
                [
                    "Buscar com as mãos ocupadas ou com um nome difícil de digitar.",
                    "Ditar um recado, uma observação ou um laudo.",
                    "Preencher vários campos com uma frase só.",
                    "Dar acesso a quem tem dificuldade com o teclado.",
                ],
                Limitations =
                [
                    "Deixe a pessoa corrigir o texto: nenhum reconhecedor acerta tudo, e os nomes próprios são os que mais saem errados.",
                    "Não dê à voz o que não pode ser desfeito, como pagar ou apagar, sem uma confirmação na tela.",
                    "O serviço do sistema pode mandar o áudio pela internet: diga isso na política de privacidade do app.",
                    "O modo só no aparelho pede Android 14 e o idioma baixado; no Windows, o idioma de fala instalado.",
                    "No Android, o silêncio que encerra é um pedido: cada serviço de fala decide se obedece.",
                    "O volume da voz só existe no Android. No Windows, a esfera reage quando o sistema percebe que alguém fala.",
                    "As palavras esperadas e a transcrição de uma gravação só valem no Android 13 ou mais novo, e a gravação precisa ser um WAV de 16 bits.",
                    "Palavra de ativação (\"Ei, app\") fica de fora: exige o microfone sempre ligado, o que só o assistente do sistema pode fazer.",
                ],
            },
            Variants =
            [
                new()
                {
                    Id = "speech.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "Campo de busca com microfone e um recado ditado com pontuação, nos campos do design system.",
                    Highlights =
                    [
                        "O texto aparece no campo enquanto se fala, e a lista já filtra; digitar cancela a voz.",
                        "\"Quero ver a pedra alta\" vira só \"pedra alta\", e uma letra trocada não atrapalha a busca.",
                        "No ditado, \"vírgula\", \"ponto final\" e \"nova linha\" viram pontuação, e \"apaga isso\" tira a última fala.",
                        "O que ainda pode mudar aparece mais claro que o texto já firme.",
                        "Sem voz, sem rede ou sem permissão, cada motivo tem a própria frase e o próprio botão.",
                    ],
                    Snippets =
                    [
                        Xaml("Uso", "speech.styled"), CSharp("Busca (Previews.cs)", "speech.styled.search"), CSharp("Ditado (Previews.cs)", "speech.styled.dictation"),
                        CSharp("Escuta (VoiceEar.cs)", "control.voiceear"), CSharp("Ligação com a tela (VoiceEars.cs)", "control.voiceears"), CSharp("Motor do Toolkit (ToolkitEngine.cs)", "control.toolkitengine"),
                        CSharp("Texto ditado (Dictation.cs)", "control.dictation"), CSharp("Busca falada (SpokenSearch.cs)", "control.spokensearch"),
                        CSharp("Botão (MicButton.cs)", "control.micbutton"), CSharp("Motivos (EarTrouble.cs)", "control.eartrouble"), CSharp("Aviso (EarNotice.cs)", "control.earnotice"),
                    ],
                },
                new()
                {
                    Id = "speech.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "Esfera que se agita com a voz, reserva preenchida por uma frase, comandos da casa e segurar para falar.",
                    Highlights =
                    [
                        "Os contornos da esfera acompanham o volume da voz, que vem direto do sistema.",
                        "Os outros palpites para a mesma frase ficam a um toque.",
                        "\"Mesa para quatro, sexta às oito da noite\" preenche três campos; a frase seguinte só troca o que menciona.",
                        "\"Acende a sala e desliga a música\" são duas ordens numa frase.",
                        "Segurar ouve, soltar envia e deslizar para a esquerda desiste; um toque curto dispensa segurar.",
                        "As frases de exemplo mostram o que dá para dizer e funcionam sem microfone.",
                        "Uma gravação em WAV também vira texto, no Android 13 ou mais novo.",
                    ],
                    Snippets =
                    [
                        Xaml("Uso", "speech.custom"), CSharp("Palpites (Previews.cs)", "speech.custom.guesses"), CSharp("Reserva (Previews.cs)", "speech.custom.booking"), CSharp("Comandos (Previews.cs)", "speech.custom.home"), CSharp("Gravação (Previews.cs)", "speech.custom.tape"),
                        CSharp("Esfera (VoiceOrb.cs)", "control.voiceorb"), CSharp("Segurar para falar (HoldToTalk.cs)", "control.holdtotalk"), CSharp("Frases de exemplo (SayThis.cs)", "control.saythis"),
                        CSharp("Motor do sistema (SystemEngine.cs)", "control.systemengine"), CSharp("No Android (SystemEngine.Android.cs)", "control.systemengine.android"), CSharp("No Windows (SystemEngine.Windows.cs)", "control.systemengine.windows"),
                        CSharp("Ler a reserva (SpokenOrders.cs)", "control.spokenbooking"), CSharp("Ler as ordens (SpokenOrders.cs)", "control.spokencommands"), CSharp("Palavras (SpokenWords.cs)", "control.spokenwords"), CSharp("Ler o WAV (WavFile.cs)", "control.wavfile"), CSharp("Motor de exemplo (VoiceEar.cs)", "control.sampleengine"),
                    ],
                },
                new()
                {
                    Id = "speech.toolkit",
                    Title = "Toolkit SpeechToText",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "CommunityToolkit.Maui",
                    Summary = "SpeechToText e OfflineSpeechToText com todas as opções à vista e os avisos na ordem em que chegam.",
                    Highlights =
                    [
                        "As duas versões têm a mesma interface: trocar uma pela outra é uma linha.",
                        "Idioma, texto enquanto fala e silêncio que encerra, para mudar e ouvir de novo.",
                        "A lista de avisos mostra como o aparelho se comporta: o que chega, quando e em que estado.",
                        "Os erros vêm como texto do motor; aqui, viram uma frase que diz o que fazer.",
                    ],
                    Snippets = [Xaml("Uso", "speech.toolkit"), CSharp("Ouvir (Previews.cs)", "speech.toolkit.code")],
                },
            ],
        },
        new()
        {
            Id = "stepper",
            Name = "Stepper",
            Icon = "NumberSymbol24",
            Category = ComponentCategory.Inputs,
            Summary = "Ajusta um número em passos fixos, como quantidade.",
            Tags = ["quantidade", "número", "contador", "carrinho", "incremento"],
            AddedOn = new DateOnly(2026, 11, 15),
            Docs = new ComponentDocs
            {
                Overview = "O Stepper aumenta e diminui um valor em passos. O nativo não mostra o número; o Estilizado junta os dois botões e o valor numa só moldura, com alvos de 44 px.",
                Properties =
                [
                    new("Minimum / Maximum", "Faixa permitida."),
                    new("Increment", "Tamanho do passo."),
                    new("Value (TwoWay)", "Valor atual."),
                ],
                UseCases = ["Quantidade num carrinho.", "Número de pessoas, noites, cópias."],
                Limitations = ["Para faixas grandes (ex.: 0 a 1000), um Entry numérico ou Slider é mais rápido."],
            },
            Variants =
            [
                Base("stepper.base", "Stepper nativo com o valor num Label ao lado."),
                new()
                {
                    Id = "stepper.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "Controle de quantidade − valor + ligado ao subtotal de uma linha de carrinho.",
                    Highlights =
                    [
                        "O valor fica entre os botões, sempre visível.",
                        "No mínimo e no máximo, o botão fica desabilitado, em vez de aceitar um toque que não faz nada.",
                        "O limite está escrito no texto da linha, antes de a pessoa esbarrar nele.",
                        "Botões de 44×44 com descrição para o leitor de tela.",
                    ],
                    Snippets = [Xaml("Uso", "stepper.styled")],
                },
                new()
                {
                    Id = "stepper.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "Contador em que o número rola na direção da mudança, com total que acompanha.",
                    Highlights =
                    [
                        "Ao aumentar, o número sobe; ao diminuir, desce: a direção confirma o toque.",
                        "No limite, o botão fica apagado no lugar, sem mexer no layout.",
                        "O total e a contagem em texto se atualizam a cada toque.",
                    ],
                    Snippets = [Xaml("Uso", "stepper.custom"), CSharp("Controle (RollingStepper.cs)", "control.rollingstepper")],
                },
                new()
                {
                    Id = "stepper.syncfusion",
                    Title = "Syncfusion Toolkit",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.Syncfusion,
                    PackageId = "Syncfusion.Maui.Toolkit",
                    Summary = "SfNumericUpDown: o número editável entre os botões, com formato, limites e passo.",
                    Highlights =
                    [
                        "Campo e botões num controle só: dá para digitar o valor em vez de tocar várias vezes.",
                        "CustomFormat formata sem código: quantidade inteira, porcentagem, moeda.",
                        "Limites e passo (SmallChange) declarados no XAML; no limite, o botão se desabilita.",
                    ],
                    Snippets = [Xaml("Uso", "stepper.syncfusion")],
                },
            ],
        },
        new()
        {
            Id = "otp",
            Name = "Código OTP",
            Icon = "Password24",
            Category = ComponentCategory.Inputs,
            Summary = "Código de verificação em caixas, com colar e avanço automático.",
            Tags = ["otp", "pin", "código", "verificação", "2fa", "senha"],
            AddedOn = new DateOnly(2026, 11, 25),
            Docs = new ComponentDocs
            {
                Overview = "O MAUI não tem controle de OTP. O OtpInput usa um único Entry invisível para a digitação e caixas só para desenhar os dígitos: assim, o teclado, o colar e o leitor de tela continuam funcionando.",
                Properties =
                [
                    new("Length", "Quantidade de dígitos (padrão 6)."),
                    new("Code (TwoWay)", "Código digitado até agora."),
                    new("HasError", "Pinta todas as caixas de erro."),
                    new("Completed (evento)", "Disparado quando todos os dígitos foram preenchidos."),
                ],
                UseCases = ["Verificação em duas etapas.", "Confirmação de e-mail ou telefone."],
                Limitations = ["O preenchimento automático do SMS (Android) exige integração extra com a plataforma."],
            },
            Variants =
            [
                Base("otp.base", "Seis Entries de um dígito com avanço de foco.",
                    "Colar o código inteiro só preenche a primeira caixa.",
                    "Apagar não volta para a caixa anterior.",
                    "O leitor de tela anuncia seis campos soltos."),
                new()
                {
                    Id = "otp.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "OtpInput: seis caixas, foco na próxima posição, colar o código inteiro e reenvio com espera.",
                    Highlights =
                    [
                        "Colar \"123 456\" ou \"123-456\" funciona: só os dígitos são aproveitados.",
                        "A caixa da próxima posição ganha o anel de foco; ninguém precisa tocar de caixa em caixa.",
                        "Confere sozinho ao completar, sem botão de enviar.",
                        "Reenviar fica bloqueado por 30 s, com a contagem à vista.",
                    ],
                    Snippets = [Xaml("Uso", "otp.custom"), CSharp("Controle (OtpInput.cs)", "control.otp")],
                },
                new()
                {
                    Id = "otp.syncfusion",
                    Title = "Syncfusion Toolkit",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.Syncfusion,
                    PackageId = "Syncfusion.Maui.Toolkit",
                    Summary = "SfOtpInput preenchido para código de SMS e sublinhado, mascarado, para PIN.",
                    Highlights =
                    [
                        "Avanço entre caixas, colar o código inteiro e apagar para trás já vêm prontos.",
                        "Três estilos (Outlined, Filled, Underlined) e estados de sucesso, aviso e erro.",
                        "Type=Password mascara os dígitos; Separator divide o código em grupos.",
                    ],
                    Snippets = [Xaml("Uso", "otp.syncfusion")],
                },
            ],
        },
        new()
        {
            Id = "picker",
            Name = "Picker",
            Icon = "Options24",
            Category = ComponentCategory.Inputs,
            Summary = "Escolha de uma opção numa lista.",
            Tags = ["select", "dropdown", "combobox", "lista", "opções", "menu"],
            AddedOn = new DateOnly(2026, 11, 16),
            Docs = new ComponentDocs
            {
                Overview = "O Picker abre a lista nativa de cada plataforma. O Estilizado põe o Picker sem borda dentro da moldura do design system, com rótulo fixo acima e uma seta que indica o menu.",
                Properties =
                [
                    new("ItemsSource / ItemDisplayBinding", "Itens e como exibi-los."),
                    new("SelectedIndex / SelectedItem (TwoWay)", "Escolha atual."),
                    new("Title", "Texto exibido antes da escolha."),
                ],
                UseCases = ["Escolher uma entre 5 e umas 15 opções."],
                Limitations =
                [
                    "Até 4 opções, chips ou RadioButton mostram tudo sem abrir nada.",
                    "Não tem busca: listas longas pedem uma tela de seleção própria.",
                ],
            },
            Variants =
            [
                Base("picker.base", "Picker nativo com Title."),
                new()
                {
                    Id = "picker.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "BorderlessPicker na moldura de campo, com seta, valor padrão e estado desabilitado.",
                    Highlights =
                    [
                        "O rótulo continua acima depois da escolha; o Title sozinho some.",
                        "A seta deixa claro que é um menu, e não um campo de texto.",
                        "A dica abaixo muda com a escolha e explica o efeito dela.",
                        "Desabilitado, ele diz o motivo em vez de só esmaecer.",
                    ],
                    Snippets = [Xaml("Uso", "picker.styled")],
                },
                new()
                {
                    Id = "picker.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "Roda de opções como no iOS, com duas colunas para a hora de um lembrete.",
                    Highlights =
                    [
                        "Mostra as opções vizinhas, o que a lista do Picker esconde.",
                        "Arrastar gira a roda e ela encaixa na opção mais próxima ao soltar.",
                        "Tocar numa opção vizinha a traz para o centro.",
                    ],
                    Snippets = [Xaml("Uso", "picker.custom"), CSharp("Controle (WheelPicker.cs)", "control.wheelpicker")],
                },
                new()
                {
                    Id = "picker.uranium",
                    Title = "UraniumUI",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "UraniumUI.Material",
                    Summary = "PickerField Material com título flutuante e botão de limpar.",
                    Highlights =
                    [
                        "Mesmo visual do TextField da biblioteca: o formulário fica uniforme sem esforço.",
                        "AllowClear permite voltar ao estado sem escolha.",
                    ],
                    Snippets = [Xaml("Uso", "picker.uranium"), Xaml("Estilo do campo (UraniumFields.xaml)", "styles.uraniumfield")],
                },
                new()
                {
                    Id = "picker.syncfusion",
                    Title = "Syncfusion Toolkit",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.Syncfusion,
                    PackageId = "Syncfusion.Maui.Toolkit",
                    Summary = "SfPicker em roda com duas colunas, faixa de seleção no tom do destaque.",
                    Highlights =
                    [
                        "Roda como no iOS: as opções vizinhas ficam visíveis, o que a lista do Picker esconde.",
                        "Várias colunas no mesmo controle, cada uma com cabeçalho.",
                        "Também abre como popup com botões de confirmar e cancelar; há versões prontas para data e hora.",
                    ],
                    Snippets = [Xaml("Uso", "picker.syncfusion")],
                },
            ],
        },
        new()
        {
            Id = "datepicker",
            Name = "DatePicker",
            Icon = "CalendarLtr24",
            Category = ComponentCategory.Inputs,
            Summary = "Seleção de data e horário.",
            Tags = ["data", "hora", "calendário", "agenda", "lembrete", "timepicker"],
            AddedOn = new DateOnly(2026, 11, 19),
            Docs = new ComponentDocs
            {
                Overview = "DatePicker e TimePicker abrem os seletores nativos. No .NET 10, Date e Time passaram a aceitar nulo; o Estilizado combina os dois num formulário com ícones e um resumo em frase.",
                Properties =
                [
                    new("Date / Time", "Valor escolhido (anuláveis no .NET 10)."),
                    new("MinimumDate / MaximumDate", "Faixa permitida."),
                    new("Format", "Formato exibido, ex.: \"dd MMM yyyy\"."),
                ],
                UseCases = ["Agendamentos, lembretes e prazos."],
                Limitations = ["O visual do seletor aberto é da plataforma e não pode ser estilizado pelo MAUI."],
            },
            Variants =
            [
                Base("datepicker.base", "DatePicker e TimePicker nativos."),
                new()
                {
                    Id = "datepicker.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "Data e horário lado a lado com ícones, limite mínimo e resumo do agendamento.",
                    Highlights =
                    [
                        "Mês por extenso (\"28 nov 2026\") evita a confusão dia/mês.",
                        "Datas passadas ficam bloqueadas; o padrão já é amanhã às 9h.",
                        "Um resumo em frase (\"amanhã às 09:00\") confirma a escolha.",
                    ],
                    Snippets = [Xaml("Uso", "datepicker.styled")],
                },
                new()
                {
                    Id = "datepicker.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "Faixa de três semanas para escolher um período arrastando de um dia a outro.",
                    Highlights =
                    [
                        "Pressione e arraste, ou marque a entrada e depois a saída.",
                        "A faixa é desenhada e estica até o dia sob o dedo (180 ms).",
                        "Dias passados ficam bloqueados; hoje tem um ponto embaixo.",
                        "Resumo em frase com o número de noites.",
                    ],
                    Snippets = [Xaml("Uso", "datepicker.custom"), CSharp("Controle (DateRangeStrip.cs)", "control.daterangestrip")],
                },
                new()
                {
                    Id = "datepicker.uranium",
                    Title = "UraniumUI",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "UraniumUI.Material",
                    Summary = "DatePickerField e TimePickerField Material, com estado vazio e botão de limpar.",
                    Highlights =
                    [
                        "Vazio é um estado válido: bom para datas opcionais.",
                        "Título flutuante igual aos demais campos da biblioteca.",
                    ],
                    Snippets = [Xaml("Uso", "datepicker.uranium"), Xaml("Estilo do campo (UraniumFields.xaml)", "styles.uraniumfield")],
                },
                new()
                {
                    Id = "datepicker.syncfusion",
                    Title = "Syncfusion Toolkit",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.Syncfusion,
                    PackageId = "Syncfusion.Maui.Toolkit",
                    Summary = "SfCalendar sempre visível com seleção de intervalo e resumo em frase.",
                    Highlights =
                    [
                        "Intervalo em dois toques: ida e volta; os dias entre eles no tom leve.",
                        "Datas passadas bloqueadas (EnablePastDates=False).",
                        "Navega por mês, ano, década e século; também abre como popup.",
                    ],
                    Snippets = [Xaml("Uso", "datepicker.syncfusion")],
                },
                new()
                {
                    Id = "datepicker.calendar",
                    Title = "Plugin.Maui.Calendar",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "Plugin.Maui.Calendar",
                    Summary = "Calendário de agenda: pontos nos dias com compromisso e a lista do dia escolhido.",
                    Highlights =
                    [
                        "Um ponto laranja embaixo dos dias com eventos; no dia escolhido, o ponto fica escuro.",
                        "Tocar num dia mostra os compromissos dele logo abaixo do mês (EventTemplate).",
                        "Deslizar troca o mês; também há as visões de uma e de duas semanas.",
                    ],
                    Snippets = [Xaml("Uso", "datepicker.calendar")],
                },
            ],
        },
        new()
        {
            Id = "signature",
            Name = "Assinatura",
            Icon = "Signature24",
            Category = ComponentCategory.Inputs,
            Summary = "Campo para assinar ou desenhar com o dedo ou o mouse.",
            Tags = ["assinatura", "desenho", "caneta", "drawing", "entrega", "termo"],
            AddedOn = new DateOnly(2026, 12, 21),
            Docs = new ComponentDocs
            {
                Overview = "O MAUI não tem campo de desenho. O Custom desenha os traços num GraphicsView, com curvas e espessura que varia com a velocidade; o DrawingView do CommunityToolkit.Maui guarda as linhas e exporta o desenho como imagem.",
                Properties =
                [
                    new("IsEmpty / Changed (SignaturePad)", "Se já há assinatura, e o aviso a cada traço, desfazer ou limpar."),
                    new("Undo() / Clear() (SignaturePad)", "Tira o último traço ou recomeça."),
                    new("Lines (DrawingView)", "As linhas desenhadas, para salvar e redesenhar depois."),
                    new("GetImageStream (DrawingView)", "Exporta o desenho como imagem PNG."),
                ],
                UseCases =
                [
                    "Confirmar o recebimento de uma entrega.",
                    "Aceitar um termo ou contrato no próprio aparelho.",
                    "Anotar à mão sobre uma tela (rabisco, marcação).",
                ],
                Limitations =
                [
                    "Uma assinatura desenhada não tem valor jurídico por si: para isso existe a assinatura digital com certificado.",
                    "Dentro de uma página que rola, o campo precisa ficar com o gesto, senão a página rola no lugar do traço.",
                ],
            },
            Variants =
            [
                new()
                {
                    Id = "signature.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "SignaturePad: traço em curvas que afina com a velocidade, linha de base com × e desfazer por traço.",
                    Highlights =
                    [
                        "Curvas entre os pontos: sem os degraus que aparecem ao ligar ponto a ponto quando o dedo corre.",
                        "Mais rápido, mais fino, como uma caneta; a espessura muda aos poucos, sem saltos.",
                        "A linha com × e \"Assine aqui\" diz onde assinar e some no primeiro traço.",
                        "Confirmar só liga depois do primeiro traço; desfazer tira só o último.",
                    ],
                    Snippets = [Xaml("Uso", "signature.custom"), CSharp("Controle (SignaturePad.cs)", "control.signaturepad")],
                },
                new()
                {
                    Id = "signature.toolkit",
                    Title = "Toolkit DrawingView",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "CommunityToolkit.Maui",
                    Summary = "DrawingView com várias linhas, cor da tinta escolhida e exportação em PNG.",
                    Highlights =
                    [
                        "IsMultiLineModeEnabled guarda todas as linhas; sem ele, cada traço apaga o anterior.",
                        "Lines é uma coleção: dá para salvar o desenho e redesenhar depois.",
                        "GetImageStream gera o PNG só com as linhas, com fundo transparente.",
                    ],
                    Snippets = [Xaml("Uso", "signature.toolkit"), CSharp("Exportar (Previews.cs)", "signature.toolkit.export")],
                },
            ],
        },
        new()
        {
            Id = "upload",
            Name = "Envio de arquivos",
            Icon = "CloudArrowUp24",
            Category = ComponentCategory.Inputs,
            Summary = "Escolher arquivos, soltá-los numa área e acompanhar o envio.",
            Tags = ["upload", "arquivo", "anexo", "enviar", "soltar", "drag and drop", "progresso"],
            AddedOn = new DateOnly(2026, 12, 21),
            Docs = new ComponentDocs
            {
                Overview = "O FilePicker do MAUI abre o seletor do sistema e devolve o arquivo. O Estilizado mostra a área, os tipos aceitos e uma lista com o andamento do envio; o Custom é uma fila com anel de progresso, pausa, nova tentativa e, no Windows, arquivos soltos na área.",
                Properties =
                [
                    new("FilePicker.PickAsync / PickMultipleAsync", "Abre o seletor do sistema; PickOptions filtra os tipos."),
                    new("DropGestureRecognizer", "Recebe o que é solto em cima (no Windows, arquivos pelo PlatformArgs)."),
                    new("Add(nome, bytes) (UploadQueue)", "Põe um arquivo na fila de envio."),
                ],
                UseCases =
                [
                    "Anexos de um chamado, de um e-mail ou de uma conversa.",
                    "Envio de documentos num cadastro.",
                ],
                Limitations =
                [
                    "Soltar arquivos é coisa de desktop: no celular, a área vira um botão que abre o seletor.",
                    "O progresso real depende de como o envio é feito (HttpClient com um conteúdo que conta os bytes).",
                ],
            },
            Variants =
            [
                new()
                {
                    Id = "upload.base",
                    Title = "Base MAUI",
                    Tier = VariantTier.Base,
                    Origin = ComponentOrigin.Native,
                    Summary = "Um Button que abre o FilePicker e um Label com o nome do arquivo.",
                    Highlights =
                    [
                        "Abre o seletor do sistema e devolve o arquivo, e só.",
                        "Não diz o que é aceito, não lista o que foi escolhido e não mostra o envio.",
                    ],
                    Snippets = [Xaml("Uso", "upload.base"), CSharp("Código (Previews.cs)", "upload.base.code")],
                },
                new()
                {
                    Id = "upload.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "Área tracejada com os tipos aceitos e, embaixo, cada arquivo com ícone, tamanho, barra de envio e X.",
                    Highlights =
                    [
                        "A área diz o que é aceito (tipos e tamanho) antes de a pessoa tentar.",
                        "Ícone pelo tipo do arquivo e tamanho legível (860 KB, 2,4 MB).",
                        "A barra some quando o envio termina, e o texto diz \"enviado\".",
                    ],
                    Snippets = [Xaml("Uso", "upload.styled"), CSharp("Linha do arquivo (Previews.cs)", "upload.styled.code")],
                },
                new()
                {
                    Id = "upload.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "UploadQueue: anel de progresso, tempo que falta, pausar e retomar, nova tentativa e arquivos soltos no Windows.",
                    Highlights =
                    [
                        "Cada arquivo diz quanto já foi e quanto tempo falta; o resumo conta os enviados.",
                        "Se o envio cair, a linha diz em que ponto e oferece tentar de novo, sem atrapalhar os outros.",
                        "No Windows, a área se destaca com arquivos em cima e aceita soltar vários de uma vez.",
                    ],
                    Snippets =
                    [
                        Xaml("Uso", "upload.custom"),
                        CSharp("Soltar arquivos (Previews.cs)", "upload.custom.drop"),
                        CSharp("Controle (UploadQueue.cs)", "control.uploadqueue"),
                    ],
                },
            ],
        },
        new()
        {
            Id = "form",
            Name = "Formulário",
            Icon = "Form24",
            Category = ComponentCategory.Inputs,
            Summary = "Cadastro inteiro: máscara, erro na hora certa, botão que espera tudo e envio que dá para cancelar.",
            Tags = ["cadastro", "validação", "máscara", "cpf", "cnpj", "telefone", "cep", "cartão", "pagamento", "senha", "etapas", "wizard", "erro", "obrigatório", "mvvm", "behavior", "dinheiro"],
            AddedOn = new DateOnly(2026, 12, 23),
            Docs = new ComponentDocs
            {
                Overview = "O MAUI não tem um controle de formulário: ele tem os campos. Um formulário completo junta quatro partes. A máscara dá forma ao que se digita, a regra diz o que está errado, a tela decide quando mostrar e o comando envia. Aqui as regras são C# puro, com testes, e servem a todos os níveis: muda só quem desenha e quem confere.",
                Properties =
                [
                    new("DataTrigger, MultiTrigger (MAUI)", "Mudam um elemento quando uma condição vale, ou quando todas valem juntas. BindingCondition olha outro elemento, e PropertyCondition, o próprio."),
                    new("[ObservableProperty], [NotifyDataErrorInfo] (Mvvm)", "A propriedade confere as próprias regras a cada mudança."),
                    new("[NotifyCanExecuteChangedFor] (Mvvm)", "Avisa o comando para conferir de novo se o botão pode ser habilitado."),
                    new("[RelayCommand(IncludeCancelCommand = true)] (Mvvm)", "Gera o comando de enviar e o de cancelar. IsRunning diz se está no meio."),
                    new("ObservableValidator (Mvvm)", "ValidateAllProperties, ValidateProperty, TrySetProperty, ClearErrors, GetErrors e HasErrors."),
                    new("MaskedBehavior (Toolkit)", "Mask e UnmaskedCharacter, o caractere que marca o lugar vago."),
                    new("ValidationBehavior (Toolkit)", "Flags (quando conferir), IsValid, ValidStyle, InvalidStyle e ForceValidateCommand. Há seis prontos e o MultiValidationBehavior, que junta vários."),
                    new("UserStoppedTypingBehavior (Toolkit)", "Command, StoppedTypingTimeThreshold e MinimumLengthThreshold."),
                    new("FormView (UraniumUI)", "SubmitCommand, IsSubmitButton, IsResetButton, ValidationHandler, ValidationPath e IsBusyIndicator."),
                    new("SfTextInputLayout (Syncfusion)", "HasError, ErrorText, HelperText e CharMaxLength."),
                    new("VaultTextField", "Mask, Error, IsApproved, Next, MaxLength e AutofillHint, além do rótulo e da dica."),
                    new("ErrorFor.Property, ErrorFor.Timing", "Ligam um campo ao erro de uma propriedade e dizem quando mostrar: OnLeave, OnTyping ou OnSubmit."),
                    new("Reveal.OnFocus, Reveal.Until", "Rola até o campo com foco caber inteiro, com a mensagem de erro, acima do teclado. Until inclui o que vem embaixo, como a força da senha."),
                    new("LargeText.Stack", "Com a letra do sistema grande, põe um embaixo do outro os campos que estavam lado a lado."),
                ],
                UseCases =
                [
                    "Cadastro com CPF, celular e endereço pelo CEP.",
                    "Pagamento com cartão.",
                    "Cadastro longo dividido em etapas, com revisão.",
                    "Valor de Pix, transferência ou meta.",
                    "Nome de usuário ou e-mail que só o servidor sabe se está livre.",
                ],
                Limitations =
                [
                    "Os gatilhos só comparam igualdade: sabem que o campo tem texto, e não que o texto está certo.",
                    "As regras conferem a conta dos dígitos, e não se o CPF, o CNPJ ou o cartão existe: isso só um serviço sabe.",
                    "O servidor é de mentira: o envio, o CEP e o nome de usuário respondem depois de uma pausa. Só três CEPs trazem a rua; os outros, a capital do estado.",
                    "O MaskedBehavior aceita letras num campo de números, não troca de desenho entre telefone fixo e celular e não aceita um dígito fixo na máscara, como o +55. No Android, texto com letras que chega de uma vez só, como o de um leitor de mesa, pode perder um caractere. Para isso existe a TextMask.",
                    "O ForceValidateCommand (Toolkit) só executa com um CancellationToken no CommandParameter. Sem ele, o toque não faz nada.",
                    "Os ValidationBehavior dizem se vale ou não vale, sem o motivo, e usam reflexão: o Toolkit avisa que podem falhar com o corte total de código (TrimMode=full).",
                    "O [EmailAddress] do .NET aceita ana@gmail, e o [Phone] aceita um número só: por isso há regras próprias.",
                    "O FormView confere os campos na tela, e não a ViewModel. O botão IsSubmitButton não cancela: para isso, chame o SubmitAsync com um CancellationToken. A caixa de seleção mostra só o ícone de erro, sem a frase.",
                    "A Syncfusion gratuita não tem DataForm nem MaskedEntry; os dois são da versão paga.",
                    "Com o celular deitado, o Android abre um editor em tela cheia nos campos do próprio MAUI e nos das bibliotecas, e o rótulo e o erro só voltam ao fechar o teclado. O VaultTextField e o FloatingField desligam isso.",
                    "O rótulo, a ajuda e os números da Syncfusion não crescem com a letra do sistema.",
                    "O preenchimento automático só existe no Android, e depende do serviço que a pessoa escolheu nele.",
                    "Fora dos exemplos: ObservableRecipient e Messenger, que trocam mensagens entre telas, e EventToCommandBehavior, que serve a qualquer controle.",
                ],
            },
            Variants =
            [
                Base("form.base", "Entry, Picker e CheckBox sem estilo, com a conferência no envio.",
                    "Teclado certo para cada campo e a tecla Próximo levando ao seguinte.",
                    "Botão que se habilita só com gatilhos no XAML: DataTrigger para um campo vazio, MultiTrigger para todos juntos.",
                    "O aviso de erro do próprio Android e do Windows, pelo Handler.") with
                {
                    Snippets = [Xaml("Uso", "form.base"), Xaml("Esperar todos os campos (MultiTrigger)", "form.base.multitrigger"), Xaml("Aviso do sistema", "form.base.native"), CSharp("Conferir no envio (Previews.cs)", "form.base.code"), CSharp("Regras (FormRules.cs)", "form.rules")],
                },
                new()
                {
                    Id = "form.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    PackageId = "CommunityToolkit.Mvvm",
                    Summary = "Cadastro completo com doze campos obrigatórios, do nome ao aceite dos termos.",
                    Highlights =
                    [
                        "O erro aparece ao sair do campo e some assim que é corrigido.",
                        "A frase diz o que falta: \"Faltam 3 números\", e não \"CPF inválido\".",
                        "O botão aceita o toque mesmo com campos faltando e leva ao primeiro erro.",
                        "O CEP traz rua e cidade, e o foco pula para o número.",
                        "\"ana@gmial.com\" ganha uma sugestão, em vez de passar despercebido.",
                        "O e-mail recusado pelo servidor vira erro do campo, e o que foi digitado continua.",
                        "Máscara que vira CNPJ na primeira letra e aceita texto colado de qualquer jeito.",
                    ],
                    Snippets =
                    [
                        Xaml("Cadastro", "form.styled"),
                        CSharp("Cadastro, a tela (FormStyledPreview.xaml.cs)", "form.styled.code"),
                        CSharp("Cadastro, a ViewModel (SignUpForm.cs)", "form.signup.viewmodel"),
                        CSharp("Regras (FormRules.cs)", "form.rules"),
                        CSharp("Regras como atributos (FormRuleAttributes.cs)", "form.attributes"),
                        CSharp("Quando mostrar o erro (ErrorFor.cs)", "form.errorfor"),
                        CSharp("Máscara (TextMask.cs)", "control.textmask"),
                        CSharp("Máscara em qualquer campo (Masked.cs)", "control.masked"),
                        Xaml("Máscaras que se adaptam", "form.styled.masks"),
                        CSharp("Campo inteiro acima do teclado (Reveal.cs)", "theming.reveal"),
                        CSharp("Preenchimento automático (Autofill.cs)", "control.autofill"),
                        CSharp("Força da senha (PasswordMeter.cs)", "form.passwordmeter"),
                        CSharp("Servidor de mentira (SignUpForm.cs)", "form.signup.server"),
                    ],
                },
                new()
                {
                    Id = "form.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    PackageId = "CommunityToolkit.Mvvm",
                    Summary = "Pagamento com cartão ao vivo, cadastro em etapas e valor em reais, tudo desenhado à mão.",
                    Highlights =
                    [
                        "O cartão se preenche junto, muda de cor com a bandeira e vira na hora do código.",
                        "O botão encolhe até virar um anel com o X de cancelar e abre com o resultado.",
                        "Cada etapa confere só os próprios campos, e a revisão mostra tudo antes do envio.",
                        "O valor entra pela direita, como na maquininha: não há vírgula para errar.",
                    ],
                    Snippets =
                    [
                        Xaml("Pagamento", "form.custom"),
                        CSharp("Pagar e cancelar (FormCustomPreview.xaml.cs)", "form.custom.code"),
                        CSharp("Pagamento, a ViewModel (FormSamples.cs)", "form.card.viewmodel"),
                        CSharp("Regras do cartão (CardRules.cs)", "form.card.rules"),
                        CSharp("Cartão ao vivo (LiveCard.cs)", "control.livecard"),
                        CSharp("Botão que se transforma (MorphButton.cs)", "control.morphbutton"),
                        Xaml("Etapas", "form.custom.steps"),
                        CSharp("Etapas (StepForm.cs)", "control.stepform"),
                        Xaml("Valor em reais", "form.custom.money"),
                        CSharp("Valor em reais (MoneyField.cs)", "control.moneyfield"),
                    ],
                },
                new()
                {
                    Id = "form.mvvm",
                    Title = "MVVM Toolkit",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "CommunityToolkit.Mvvm",
                    Summary = "As regras e os erros na ViewModel, com o código repetido escrito pelos geradores.",
                    Highlights =
                    [
                        "Conferir enquanto digita, com todos os erros de uma vez.",
                        "Botão que só se habilita com tudo certo.",
                        "Envio com cancelar e com nova tentativa quando a rede cai.",
                        "Regra que olha dois campos, valor errado recusado e conferência de tudo numa chamada.",
                        "Um laboratório para ver o que cada atributo do .NET aceita.",
                    ],
                    Snippets =
                    [
                        Xaml("Uso", "form.mvvm"),
                        CSharp("Conferir enquanto digita", "form.mvvm.typing"),
                        CSharp("Botão que só se habilita com tudo certo", "form.mvvm.canexecute"),
                        CSharp("Enviar com cancelar", "form.mvvm.cancel"),
                        CSharp("Regra que olha dois campos", "form.mvvm.cross"),
                        CSharp("Recusar o valor errado", "form.mvvm.tryset"),
                        CSharp("Conferir tudo e apagar os erros", "form.mvvm.all"),
                        CSharp("Atributos do .NET", "form.mvvm.annotations"),
                    ],
                },
                new()
                {
                    Id = "form.toolkit",
                    Title = "CommunityToolkit",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "CommunityToolkit.Maui",
                    Summary = "Máscaras, regras e foco como comportamentos no Entry comum, sem ViewModel.",
                    Highlights =
                    [
                        "MaskedBehavior para CPF, celular, CEP e um código com letras.",
                        "As seis regras prontas e várias delas juntas numa senha.",
                        "Botão que junta o IsValid de cada regra, só no XAML.",
                        "Busca que espera a pessoa parar de digitar.",
                        "Campo cheio pula para o próximo, e o último fecha o teclado.",
                    ],
                    Snippets =
                    [
                        Xaml("Máscaras", "form.toolkit.masks"),
                        Xaml("Regras prontas", "form.toolkit.rules"),
                        Xaml("Várias regras juntas", "form.toolkit.multi"),
                        Xaml("Botão que espera todas", "form.toolkit.button"),
                        Xaml("Quando conferir", "form.toolkit.flags"),
                        Xaml("Esperar parar de digitar", "form.toolkit.typing"),
                        Xaml("Pular para o próximo", "form.toolkit.focus"),
                        CSharp("Código (FormToolkitPreview.xaml.cs)", "form.toolkit.code"),
                    ],
                },
                new()
                {
                    Id = "form.uranium",
                    Title = "UraniumUI",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "UraniumUI.Material",
                    Summary = "Um controle de formulário de verdade, e outro que cria os campos a partir de uma classe.",
                    Highlights =
                    [
                        "O FormView acha os campos de dentro, mostra os erros e só envia com tudo certo.",
                        "Regras prontas e uma própria no mesmo campo.",
                        "A resposta do servidor volta para o campo certo pelo ValidationPath.",
                        "O AutoFormView monta o formulário inteiro com os atributos da classe.",
                    ],
                    Snippets =
                    [
                        Xaml("FormView", "form.uranium"),
                        Xaml("Estilos do campo e do botão", "form.uranium.style"),
                        Xaml("Estilo do campo (UraniumFields.xaml)", "styles.uraniumfield"),
                        Xaml("Conferir no servidor", "form.uranium.server"),
                        Xaml("AutoFormView", "form.uranium.auto"),
                        CSharp("A classe que vira formulário (UraniumRules.cs)", "form.uranium.model"),
                        CSharp("Código (FormUraniumPreview.xaml.cs)", "form.uranium.code"),
                        CSharp("Regras próprias (UraniumRules.cs)", "form.uranium.rules"),
                    ],
                },
                new()
                {
                    Id = "form.syncfusion",
                    Title = "Syncfusion Toolkit",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.Syncfusion,
                    PackageId = "Syncfusion.Maui.Toolkit",
                    Summary = "O campo da Syncfusion com as regras do MVVM Toolkit, e números com limite.",
                    Highlights =
                    [
                        "O erro da ViewModel toma o lugar da ajuda, na borda e no texto.",
                        "Orçamento em reais e quantidade que não saem da faixa.",
                    ],
                    Snippets =
                    [
                        Xaml("Erro da ViewModel", "form.syncfusion"),
                        Xaml("Números com limite", "form.syncfusion.numbers"),
                        CSharp("Código (FormSyncfusionPreview.xaml.cs)", "form.syncfusion.code"),
                        CSharp("A ViewModel (FormSamples.cs)", "form.mvvm.canexecute"),
                    ],
                },
            ],
        },
    ];
}
