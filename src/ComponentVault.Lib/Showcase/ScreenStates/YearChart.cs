using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.ScreenStates;

/// <summary>Conteúdo pesado de propósito: 52 barras, uma por semana, cada uma um elemento da tela.</summary>
public class YearChart : Grid
{
    public YearChart()
    {
        (HeightRequest, ColumnSpacing) = (120, 2);
        SemanticProperties.SetDescription(this, "Vendas por semana, no ano");
        for (var week = 0; week < 52; week++)
        {
            ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            var bar = new Border
            {
                StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 1.5 }, VerticalOptions = LayoutOptions.End,
                HeightRequest = 34 + 70 * Math.Abs(Math.Sin(week * 0.21)) + week % 5 * 3,
            };
            bar.SetDynamicResource(BackgroundColorProperty, week > 47 ? "Accent" : "HairlineStrong");
            this.Add(bar, week);
        }
    }
}
