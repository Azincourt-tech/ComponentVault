using System.ComponentModel;
using ComponentVault.Core.ViewModels;

namespace ComponentVault.App.Views.About;

public partial class AboutPage : ContentPage
{
    private readonly UpdateViewModel _update;
    private UpdateStage _spoken;

    public AboutPage(AboutViewModel viewModel, UpdateViewModel update)
    {
        InitializeComponent();
        BindingContext = viewModel;
        UpdateCard.BindingContext = _update = update;
        Dock.FoldWith(this, DockFade, PageScroll);
    }

    // A UpdateViewModel vive mais que a página: presa ao evento dela, a página nunca seria solta.
    protected override void OnAppearing()
    {
        base.OnAppearing();
        _spoken = _update.Stage;
        _update.PropertyChanged += OnUpdateChanged;
        RankButtons();
    }

    protected override void OnDisappearing()
    {
        _update.PropertyChanged -= OnUpdateChanged;
        base.OnDisappearing();
    }

    private void OnUpdateChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(UpdateViewModel.HasUpdate)) RankButtons();
        else if (e.PropertyName == nameof(UpdateViewModel.TroubleText) && _update.TroubleText is { } trouble) SemanticScreenReader.Announce(trouble);
        else if (e.PropertyName == nameof(UpdateViewModel.Headline) && _update.Stage != _spoken)
        {
            _spoken = _update.Stage;
            SemanticScreenReader.Announce(_update.Headline);
        }
    }

    // Um botão principal por tela: havendo versão nova, é o dela.
    private void RankButtons()
    {
        var (primary, secondary) = ((Style)Application.Current!.Resources["PrimaryButton"], (Style)Application.Current.Resources["SecondaryButton"]);
        (CodeButton.Style, ActionButton.Style) = _update.HasUpdate ? (secondary, primary) : (primary, secondary);
    }
}
