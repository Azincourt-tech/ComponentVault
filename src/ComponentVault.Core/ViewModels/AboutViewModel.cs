using CommunityToolkit.Mvvm.Input;
using ComponentVault.Core.Abstractions;
using ComponentVault.Core.Navigation;
using ComponentVault.Core.Services.Credits;

namespace ComponentVault.Core.ViewModels;

/// <summary>A tela Sobre: o que é o app, a versão e o trabalho de terceiros que ele leva.</summary>
public sealed partial class AboutViewModel : BaseViewModel
{
    private readonly INavigationService _navigation;
    private readonly ILinkService _links;

    public AboutViewModel(IAppInfoService app, INavigationService navigation, ILinkService links)
    {
        _navigation = navigation;
        _links = links;
        Title = "Sobre";
        VersionText = $"Versão {app.Version}";
        Groups =
        [
            Group("Bibliotecas dos componentes", CreditGroup.Components),
            Group("Base do app", CreditGroup.Foundation),
            Group("Letras e ícones", CreditGroup.Look),
            Group("Mídia", CreditGroup.Media),
        ];
    }

    public string VersionText { get; }

    public IReadOnlyList<CreditGroupModel> Groups { get; }

    private static CreditGroupModel Group(string title, CreditGroup group) =>
        new(title, [.. CreditList.All.Where(c => c.Group == group).OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase)]);

    [RelayCommand]
    private Task OpenCreditAsync(Credit? credit) => credit is null ? Task.CompletedTask : OpenAsync(credit);

    [RelayCommand]
    private Task OpenAppLicenseAsync() => OpenAsync(CreditList.App);

    [RelayCommand]
    private async Task OpenCodeAsync() =>
        ErrorMessage = await _links.OpenAsync(CreditList.App.Url) ? null : $"Não deu para abrir o navegador. O endereço é {CreditList.App.Url}";

    private Task OpenAsync(Credit credit) =>
        _navigation.GoToAsync(Routes.License, new Dictionary<string, object> { [Routes.Params.ComponentId] = credit.Id });
}

public sealed record CreditGroupModel(string Title, IReadOnlyList<Credit> Items);
