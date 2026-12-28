using ComponentVault.App.Controls;
using ComponentVault.Core.ViewModels;

namespace ComponentVault.App.Views.Home;

public partial class HomePage : ContentPage
{
    private readonly HomeViewModel _viewModel;

    public HomePage(HomeViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
        Dock.FoldWith(this, DockFade, PageScroll);
    }

    // Só animação: voltando de um detalhe aberto pelos recentes, ícone e título descem para a linha.
    protected override void OnAppearing()
    {
        base.OnAppearing();
        Hero.PlayReturn(Root);
        Dispatcher.DispatchDelayed(Hero.ReturnLength, _viewModel.Appeared);
    }
}
