using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ComponentVault.Core.Abstractions;
using ComponentVault.Core.Navigation;
using ComponentVault.Core.Services.Credits;

namespace ComponentVault.Core.ViewModels;

/// <summary>Um crédito aberto: autores, licença, o texto dela e o endereço do projeto.</summary>
public sealed partial class LicenseViewModel(ILinkService links) : BaseViewModel, INavigationAware
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNote))]
    private Credit? _credit;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasText))]
    private string? _text;

    public bool HasNote => Credit?.Note is not null;

    public bool HasText => Text is not null;

    public void OnNavigatedTo(IReadOnlyDictionary<string, object> parameters)
    {
        if (!parameters.TryGetValue(Routes.Params.ComponentId, out var id) || CreditList.Find(id.ToString()!) is not { } credit) return;

        Credit = credit;
        Title = credit.Name;
        Text = CreditList.TextOf(credit);
    }

    [RelayCommand]
    private async Task OpenSiteAsync()
    {
        if (Credit is not { } credit) return;
        ErrorMessage = await links.OpenAsync(credit.Url) ? null : $"Não deu para abrir o navegador. O endereço é {credit.Url}";
    }
}
