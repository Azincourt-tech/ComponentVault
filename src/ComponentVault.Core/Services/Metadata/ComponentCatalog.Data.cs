using ComponentVault.Core.Models;

namespace ComponentVault.Core.Services.Metadata;

internal static partial class ComponentCatalog
{
    private static IEnumerable<ComponentItem> Data() =>
    [
        new()
        {
            Id = "chart",
            Name = "Chart",
            Icon = "DataBarVertical24",
            Category = ComponentCategory.Data,
            Summary = "Gráficos de tendência, comparação e proporção.",
            Tags = ["gráfico", "chart", "kpi", "sparkline", "livecharts", "rosca", "barras"],
            AddedOn = new DateOnly(2026, 11, 24),
            Docs = new ComponentDocs
            {
                Overview = "O MAUI não tem gráficos prontos. Para indicadores pequenos, desenhar com Microsoft.Maui.Graphics é leve e dispensa bibliotecas; para eixos, legendas e interação, o LiveCharts2 já traz tudo, sobre o SkiaSharp.",
                Properties =
                [
                    new("Series", "Séries do LiveCharts (ColumnSeries, LineSeries, PieSeries)."),
                    new("XAxes / YAxes", "Rótulos, limites e linhas de grade dos eixos."),
                    new("Points (Sparkline)", "Valores em texto, ex.: \"3 5 4 8\"."),
                ],
                UseCases = ["Indicadores com tendência.", "Comparar períodos e proporções."],
                Limitations = ["Gráficos não substituem o número: mostre o valor em texto também."],
            },
            Variants =
            [
                new()
                {
                    Id = "chart.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "Barras feitas com Border numa grade de 7 colunas, com linha de meta e barra selecionada.",
                    Highlights =
                    [
                        "Altura proporcional ao valor, recalculada quando o gráfico muda de largura.",
                        "Tocar numa barra a destaca e mostra o valor no título.",
                        "Linha da meta na altura proporcional, por trás das barras.",
                        "Bom para poucos pontos; com eixos e zoom, use uma biblioteca.",
                    ],
                    Snippets = [Xaml("Uso", "chart.styled")],
                },
                new()
                {
                    Id = "chart.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "Cards de indicador com sparkline e minibarras desenhadas em GraphicsView.",
                    Highlights =
                    [
                        "O número vem em primeiro lugar; o gráfico só mostra a tendência, sem eixos.",
                        "Variação com seta e texto, não só pela cor vermelha ou verde.",
                        "Só o período atual na cor de destaque; o resto fica neutro.",
                    ],
                    Snippets = [Xaml("Uso", "chart.custom"), CSharp("Desenho (MiniCharts.cs)", "control.sparkline")],
                },
                new()
                {
                    Id = "chart.livecharts",
                    Title = "LiveCharts2",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "LiveChartsCore.SkiaSharpView.Maui",
                    Summary = "Colunas com linha de meta e gráfico de rosca, nas cores do tema.",
                    Highlights =
                    [
                        "Paleta tirada dos tokens: destaque para o dado, tinta para a meta, neutros para o resto.",
                        "Grade só horizontal e em linha fina; rótulos de 13 px legíveis.",
                        "Rosca com legenda ao lado em vez de rótulos espremidos nas fatias.",
                        "Recria as cores ao trocar entre claro e escuro.",
                    ],
                    Snippets = [Xaml("Uso", "chart.livecharts"), CSharp("Séries e eixos", "chart.livecharts.code")],
                },
                new()
                {
                    Id = "chart.syncfusion",
                    Title = "Syncfusion Toolkit",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.Syncfusion,
                    PackageId = "Syncfusion.Maui.Toolkit",
                    Summary = "Colunas com o mês atual em destaque e rosca com o total no meio, com os tokens do design system.",
                    Highlights =
                    [
                        "PointColorPath dá cor por ponto: só o mês atual em destaque, o resto neutro.",
                        "Eixos e grade estilizados com os tokens; sem linha de eixo vertical nem marcas.",
                        "A rosca aceita qualquer view no meio (CenterView) para o número principal.",
                        "Tooltip e animação de entrada já vêm prontos.",
                    ],
                    Snippets = [Xaml("Uso", "chart.syncfusion")],
                },
                new()
                {
                    Id = "chart.microcharts",
                    Title = "Microcharts",
                    Tier = VariantTier.Library,
                    Origin = ComponentOrigin.FreeLibrary,
                    PackageId = "Microcharts.Maui",
                    Summary = "Microcharts: mini gráficos de linha, rosca e medidor em cards.",
                    Highlights =
                    [
                        "Leve: desenha direto com SkiaSharp, bom para gráficos pequenos dentro de cards.",
                        "Cores da paleta e a fonte do design system passadas ao gráfico.",
                        "Sem eixos nem interação: para isso, prefira LiveCharts ou Syncfusion.",
                    ],
                    Snippets = [Xaml("Uso", "chart.microcharts")],
                },
            ],
        },
        new()
        {
            Id = "datagrid",
            Name = "Tabela",
            Icon = "Table24",
            Category = ComponentCategory.Data,
            Summary = "Dados em linhas e colunas, com ordenação e seleção.",
            Tags = ["tabela", "datagrid", "grade", "planilha", "ordenar", "colunas"],
            AddedOn = new DateOnly(2026, 12, 21),
            Docs = new ComponentDocs
            {
                Overview = "O MAUI não tem tabela, e nenhuma biblioteca livre com .NET 10 traz uma (o Maui.DataGrid parou no .NET 9). O Base escreve as células num Grid; o Estilizado monta a tabela no código com ordenação e linhas alternadas; o Custom fixa a primeira coluna e rola as outras para os lados.",
                Properties =
                [
                    new("Load(columns, items) (DataTable)", "Colunas (título, largura, texto e chave de ordenação) e as linhas."),
                    new("RowSelected / Sorted (DataTable)", "Linha tocada e mudança de ordenação."),
                ],
                UseCases =
                [
                    "Comparar itens por vários números: preços, estoque, métricas.",
                    "Relatórios e listas administrativas no desktop.",
                ],
                Limitations =
                [
                    "No celular, tabela larga cansa: prefira uma lista com os dois ou três dados que importam e o resto no detalhe.",
                    "Com centenas de linhas, troque as grades por uma lista virtualizada (CollectionView) com o mesmo desenho por linha.",
                ],
            },
            Variants =
            [
                Base("datagrid.base", "Grid com Labels: cabeçalho em negrito e uma célula por Label.",
                    "Cada célula é escrita à mão, e não dá para ordenar.",
                    "Nada separa as linhas, e colunas a mais não cabem no celular."),
                new()
                {
                    Id = "datagrid.styled",
                    Title = "Estilizado",
                    Tier = VariantTier.Styled,
                    Origin = ComponentOrigin.Native,
                    Summary = "Tabela montada no código: ordena ao tocar no cabeçalho, linhas alternadas e uma coluna a menos no celular.",
                    Highlights =
                    [
                        "O cabeçalho diz por qual coluna está ordenado e em que sentido (↑ ↓).",
                        "Números à direita, para comparar de relance; o nível vem com o ponto na cor dele.",
                        "No celular, a coluna de data sai, para o resto caber sem rolar.",
                    ],
                    Snippets = [Xaml("Uso", "datagrid.styled")],
                },
                new()
                {
                    Id = "datagrid.custom",
                    Title = "Custom",
                    Tier = VariantTier.Custom,
                    Origin = ComponentOrigin.Custom,
                    Summary = "DataTable: primeira coluna fixa, as outras rolando para os lados, com ordenação e seleção da linha inteira.",
                    Highlights =
                    [
                        "Como numa planilha: o nome fica à vista enquanto os números rolam por baixo.",
                        "A coluna fixa ganha uma sombra quando há colunas escondidas atrás dela.",
                        "Tocar numa linha a marca nos dois lados ao mesmo tempo.",
                        "Genérica: as colunas dizem o título, a largura, o texto e a chave de ordenação.",
                    ],
                    Snippets =
                    [
                        Xaml("Uso", "datagrid.custom"),
                        CSharp("Colunas (Previews.cs)", "datagrid.custom.columns"),
                        CSharp("Controle (DataTable.cs)", "control.datatable"),
                    ],
                },
            ],
        },
    ];
}
