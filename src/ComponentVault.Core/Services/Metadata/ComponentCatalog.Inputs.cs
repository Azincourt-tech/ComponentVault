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
                Overview = "O Entry captura texto de uma linha. Sozinho ele não tem rótulo, dica nem estado de erro: a versão estilizada embrulha o Entry num controle com essas peças e altura mínima de 48px.",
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
                    "A borda nativa difere entre Android (sublinhado) e Windows (caixa); o estilizado remove e desenha a própria.",
                    "Não existe estado de erro nativo: precisa ser modelado na ViewModel.",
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
                        "Valida no envio, não a cada tecla; depois do erro, revalida ao digitar para ele sumir assim que corrigido.",
                        "Cada erro aparece embaixo do próprio campo, e uma linha de status resume o resultado.",
                        "Foco com anel de 2px na cor de destaque e botão de limpar que só aparece com texto.",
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
                        "Tocar em qualquer ponto da moldura foca o campo, inclusive sobre o rótulo.",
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
                        "AllowClear e AccentColor resolvidos por propriedade, sem template.",
                    ],
                    Snippets = [Xaml("Uso", "entry.uranium")],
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
                Overview = "O Editor é o campo de várias linhas do MAUI. Com AutoSize=\"TextChanges\" ele cresce conforme o texto; o estilizado limita essa altura e mostra quanto falta para o limite.",
                Properties =
                [
                    new("AutoSize", "TextChanges faz o Editor crescer com o conteúdo."),
                    new("MaxLength", "Limite de caracteres aceito."),
                    new("MinimumHeightRequest / MaximumHeightRequest", "Faixa de altura antes de começar a rolar."),
                ],
                UseCases = ["Descrições, comentários e observações."],
                Limitations = ["Sem altura definida, o Editor colapsa para uma linha em alguns layouts."],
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
                        "Começa com 3 linhas e cresce até ~8; depois rola, para o formulário não pular.",
                        "Contador fica neutro, vira aviso a 90% e erro no limite.",
                        "O leitor de tela anuncia quantos caracteres restam, não a fração.",
                    ],
                    Snippets = [Xaml("Uso", "editor.styled")],
                },
                new()
                {
                    Id = "editor.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "Editor de Markdown com prévia renderizada em Labels, sem WebView.",
                    Highlights =
                    [
                        "Escrever e Prévia na mesma área, com a pílula deslizante e um fade curto.",
                        "Títulos, listas, citação, bloco de código, negrito, itálico, código e links.",
                        "A prévia usa as fontes e os tokens do app, então acompanha os três temas.",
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
                Overview = "O SearchBar nativo traz ícone e limpar, mas a lista de sugestões fica por conta do app. O estilizado usa o VaultTextField e filtra uma lista enquanto se digita.",
                Properties =
                [
                    new("Text / TextChanged", "Termo atual; filtra a cada alteração."),
                    new("SearchButtonPressed / SearchCommand", "Confirmação explícita (tecla Enter)."),
                    new("Placeholder", "Diga o que dá para buscar."),
                ],
                UseCases = ["Encontrar um item numa lista conhecida.", "Atalho para telas e comandos."],
                Limitations = ["Em listas grandes, filtre na ViewModel com debounce para não travar a digitação."],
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
                        "O trecho que casou aparece em negrito, para conferir o resultado num relance.",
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
                        "Ocupa só um botão até ser chamada; abre na largura toda em 280ms.",
                        "Sem texto mostra sugestões; digitando, até cinco resultados com o trecho em destaque.",
                        "Ignora acentos e maiúsculas (\"icone\" acha \"Ícones\").",
                        "Enter abre o primeiro resultado; o X fecha na ordem inversa.",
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
                    Snippets = [Xaml("Uso", "searchbar.uranium")],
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
                Overview = "O Stepper aumenta e diminui um valor em passos. O nativo não mostra o número; o estilizado junta − valor + numa só moldura, com alvos de 44px.",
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
                        "No mínimo e no máximo o botão é desabilitado, em vez de aceitar um toque que não faz nada.",
                        "O limite está escrito no texto da linha, antes de o usuário esbarrar nele.",
                        "Botões de 44×44 com descrição para leitor de tela.",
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
                        "Ao aumentar o número sobe; ao diminuir, desce: a direção confirma o toque.",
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
                        "Limites e passo (SmallChange) declarados no XAML; no limite o botão desabilita.",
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
                Overview = "Não existe controle de OTP no MAUI. O OtpInput usa um único Entry invisível para a digitação e caixas só para desenhar os dígitos, então teclado, colar e leitor de tela continuam funcionando.",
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
                        "A caixa da próxima posição ganha o anel de foco; não há caixa para tocar uma a uma.",
                        "Confere sozinho ao completar, sem botão de enviar.",
                        "Reenviar fica bloqueado por 30s com contagem visível.",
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
                Overview = "O Picker abre a lista nativa de cada plataforma. O estilizado põe o Picker sem borda dentro da moldura do design system, com rótulo fixo acima e chevron indicando que é um menu.",
                Properties =
                [
                    new("ItemsSource / ItemDisplayBinding", "Itens e como exibi-los."),
                    new("SelectedIndex / SelectedItem (TwoWay)", "Escolha atual."),
                    new("Title", "Texto exibido antes da escolha."),
                ],
                UseCases = ["Escolher uma entre 5 e ~15 opções."],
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
                    Summary = "BorderlessPicker na moldura de campo, com chevron, valor padrão e estado desabilitado.",
                    Highlights =
                    [
                        "O rótulo continua acima depois da escolha; o Title sozinho some.",
                        "Chevron deixa claro que é um menu, não um campo de texto.",
                        "A dica abaixo muda com a escolha e explica o efeito dela.",
                        "Desabilitado diz o motivo em vez de só esmaecer.",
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
                    Summary = "PickerField Material com título flutuante e limpar.",
                    Highlights =
                    [
                        "Mesmo visual do TextField da biblioteca: formulário consistente sem esforço.",
                        "AllowClear permite voltar ao estado sem escolha.",
                    ],
                    Snippets = [Xaml("Uso", "picker.uranium")],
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
                        "Também abre como popup com confirmar e cancelar; há versões prontas para data e hora.",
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
                Overview = "DatePicker e TimePicker abrem os seletores nativos. No .NET 10, Date e Time passaram a aceitar nulo; o estilizado combina os dois num formulário com ícones e um resumo em linguagem natural.",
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
                        "Pressione e arraste, ou toque na entrada e depois na saída.",
                        "A faixa é desenhada e estica até o dia sob o dedo (180ms).",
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
                    Summary = "DatePickerField e TimePickerField Material, com estado vazio e limpar.",
                    Highlights =
                    [
                        "Vazio é um estado válido: bom para datas opcionais.",
                        "Título flutuante igual aos demais campos da biblioteca.",
                    ],
                    Snippets = [Xaml("Uso", "datepicker.uranium")],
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
                        "Um ponto coral embaixo dos dias com eventos; no dia escolhido, o ponto fica branco.",
                        "Tocar num dia mostra os compromissos dele logo abaixo do mês (EventTemplate).",
                        "Troca de mês deslizando; também tem as visões de semana e duas semanas.",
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
                    "Uma assinatura desenhada não tem valor jurídico por si: para isso entra uma assinatura digital com certificado.",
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
                        "Curvas entre os pontos: sem os degraus de ligar ponto a ponto quando o dedo corre.",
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
    ];
}
