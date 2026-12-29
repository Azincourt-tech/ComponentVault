using ComponentVault.Core.ViewModels;

namespace ComponentVault.App.Views.About;

public partial class AboutPage : ContentPage
{
    public AboutPage(AboutViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        Dock.FoldWith(this, DockFade, PageScroll);
    }
}
