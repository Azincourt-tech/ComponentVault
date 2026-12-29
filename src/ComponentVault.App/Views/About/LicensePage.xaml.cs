using System.Collections.ObjectModel;
using ComponentVault.Core.ViewModels;

namespace ComponentVault.App.Views.About;

public partial class LicensePage : ContentPage, IQueryAttributable
{
    private readonly LicenseViewModel _viewModel;

    public LicensePage(LicenseViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
        Dock.FoldWith(this, DockFade, PageScroll);
    }

    // Só repassa: IQueryAttributable é do MAUI e a ViewModel não pode conhecê-lo (RNF 7.1).
    public void ApplyQueryAttributes(IDictionary<string, object> query) =>
        _viewModel.OnNavigatedTo(new ReadOnlyDictionary<string, object>(query));

    private void OnBackTapped(object? sender, TappedEventArgs e) => _ = Shell.Current?.GoToAsync("..");
}
