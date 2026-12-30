using ComponentVault.App.Controls;
using ComponentVault.Core.ViewModels;

namespace ComponentVault.App.Views.Home;

public partial class HomePage : ContentPage
{
    private readonly HomeViewModel _viewModel;
    private readonly UpdateViewModel _update;

    public HomePage(HomeViewModel viewModel, UpdateViewModel update)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
        _update = update;
        Dock.FoldWith(this, DockFade, PageScroll);

        // A Home é a raiz do app e vive tanto quanto a UpdateViewModel.
        update.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(UpdateViewModel.IsOffered)) OfferUpdate();
        };
        PageScroll.Scrolled += (_, _) => OfferUpdate();
    }

    // Só animação: voltando de um detalhe aberto pelos recentes, ícone e título descem para a linha.
    protected override void OnAppearing()
    {
        base.OnAppearing();
        Hero.PlayReturn(Root);
        Dispatcher.DispatchDelayed(Hero.ReturnLength, () =>
        {
            _viewModel.Appeared();
            OfferUpdate();
        });
    }

    // O aviso empurra o que está embaixo dele. Com a página rolada, ele espera: a lista pularia sob o dedo.
    private void OfferUpdate()
    {
        if (!_update.IsOffered)
        {
            UpdateSlot.IsVisible = false;
            return;
        }
        if (UpdateSlot.IsVisible || PageScroll.ScrollY > 8) return;
        UpdateSlot.Content ??= (View)((DataTemplate)Resources["UpdateNotice"]).CreateContent();
        UpdateSlot.Content.BindingContext = _update;
        UpdateSlot.IsVisible = true;
    }
}
