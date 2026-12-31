using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Cards;

[ShowcasePreview("card.base")]
public partial class CardBasePreview : ContentView
{
    public CardBasePreview() => InitializeComponent();
}

[ShowcasePreview("card.styled")]
public partial class CardStyledPreview : ContentView
{
    public CardStyledPreview() => InitializeComponent();
}

[ShowcasePreview("card.syncfusion")]
public partial class CardSyncfusionPreview : ContentView
{
    public CardSyncfusionPreview() => InitializeComponent();

    // Os avisos dispensados voltam, para dar para testar de novo.
    private void OnRestoreClicked(object? sender, EventArgs e)
    {
        BuildCard.IsDismissed = false;
        ReviewCard.IsDismissed = false;
        QuotaCard.IsDismissed = false;
    }
}

[ShowcasePreview("card.custom")]
public partial class CardCustomPreview : ContentView
{
    public CardCustomPreview()
    {
        InitializeComponent();
        Guide.Selected = 0;
    }

    // A dica acompanha a face visível.
    private void OnCardPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(FlipCard.IsFlipped) || SideLabel is null) return;
        SideLabel.Text = TapWord.Say(CreditCard.IsFlipped ? "Toque para voltar à frente" : "Toque no cartão para ver o verso");
        Guide.Selected = CreditCard.IsFlipped ? 1 : 0;
    }

    private void OnStatePicked(object? sender, int state)
    {
        if (CreditCard.IsFlipped != (state == 1)) _ = CreditCard.FlipAsync();
    }
}
