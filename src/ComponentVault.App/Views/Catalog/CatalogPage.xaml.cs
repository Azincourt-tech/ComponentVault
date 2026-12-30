using System.Collections.ObjectModel;
using System.ComponentModel;
using ComponentVault.App.Controls;
using ComponentVault.Core.Navigation;
using ComponentVault.Core.ViewModels;
using ComponentVault.Lib.Theming;

namespace ComponentVault.App.Views.Catalog;

public partial class CatalogPage : ContentPage, IQueryAttributable
{
    // 960px de conteúdo do cabeçalho (ContentMaxWidth menos 40 de cada lado) + 8px de cada lado, que é o
    // recuo interno das linhas: assim os ícones da lista alinham com a busca e os filtros.
    private const double ContentWidth = 976;

    private readonly CatalogViewModel _viewModel;
    private bool _appeared;

    public CatalogPage(CatalogViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
        Dock.FoldWith(this, DockFade, ResultsList);
    }

    // Só animação: a lista entra em cascata ao abrir e a cada troca de filtro, não a cada tecla.
    // Ao voltar do detalhe a página reaparece, mas a lista já estava lá: entra parada, e só o
    // ícone e o título da linha tocada descem do cabeçalho do detalhe.
    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (!_appeared) Cascade.Begin();
        else Hero.PlayReturn(Root);
        // Depois da animação de volta, que pousa na linha tocada: a lista não pode mudar antes.
        Dispatcher.DispatchDelayed(Hero.ReturnLength, _viewModel.Refresh);
        _appeared = true;
        _viewModel.PropertyChanged += OnViewModelChanged;
    }

    // Só repassa: IQueryAttributable é do MAUI e a ViewModel não pode conhecê-lo (RNF 7.1).
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        _viewModel.OnNavigatedTo(new ReadOnlyDictionary<string, object>(query));
        if (!query.ContainsKey(Routes.Params.Search)) return;
        if (SearchField.IsLoaded) SearchField.FocusInput();
        else SearchField.Loaded += OnSearchLoaded;
    }

    private void OnSearchLoaded(object? sender, EventArgs e)
    {
        SearchField.Loaded -= OnSearchLoaded;
        Dispatcher.Dispatch(SearchField.FocusInput);
    }

    protected override void OnDisappearing()
    {
        // A ViewModel é singleton e vive mais que esta página.
        _viewModel.PropertyChanged -= OnViewModelChanged;
        base.OnDisappearing();
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CatalogViewModel.SelectedCategory)) Cascade.Begin();
        else if (e.PropertyName == nameof(CatalogViewModel.Results)) Accessible.AnnounceWhenStill(this, () => _viewModel.ResultSummary);
    }

    // Só layout: no Windows a CollectionView recorta itens quando tem MaximumWidthRequest,
    // então ela ocupa a largura toda e a margem lateral centraliza a coluna.
    private void OnPageSizeChanged(object? sender, EventArgs e)
    {
        if (sender is not View root || root.Width <= 0) return;

        var minimum = Adaptive.Current.IsCompact ? 12 : 32;
        var side = Math.Max(minimum, (root.Width - ContentWidth) / 2);
        ResultsList.Margin = new Thickness(side, 0, side, 0);
    }
}
