using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ComponentVault.Core.Abstractions;
using ComponentVault.Core.Models;
using ComponentVault.Core.Navigation;
using ComponentVault.Core.Presentation;
using ComponentVault.Core.Services.Highlighting;
using ComponentVault.Core.Services.Metadata;
using ComponentVault.Core.Services.Shelf;
using ComponentVault.Core.Services.Snippets;

namespace ComponentVault.Core.ViewModels;

public sealed partial class ComponentDetailViewModel : BaseViewModel, INavigationAware
{
    public static readonly TimeSpan CopyFeedbackDuration = TimeSpan.FromSeconds(2);

    private readonly IComponentMetadataService _metadata;
    private readonly ISnippetRepository _snippets;
    private readonly ISyntaxHighlighter _highlighter;
    private readonly IClipboardService _clipboard;
    private readonly IFileExportService _files;
    private readonly TimeProvider _time;
    private readonly IComponentShelf _shelf;
    private CancellationTokenSource? _feedbackCts;
    private CodeSnippetModel? _copied;
    private bool _exporting;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Subtitle), nameof(Docs), nameof(IsLoaded))]
    private ComponentItem? _component;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanCompare), nameof(CompareVariants))]
    private IReadOnlyList<VariantOption> _variants = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PositionText), nameof(PresentVariantId))]
    private VariantOption? _selectedVariant;

    // Montado na primeira leitura: separar o código em tokens custa, e a maioria das visitas não abre a aba.
    private IReadOnlyList<CodeSnippetModel>? _snippetModels;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPreviewTab), nameof(IsCompareTab), nameof(IsDocsTab), nameof(IsCodeTab), nameof(ShowsTiers), nameof(CompareVariants), nameof(VisibleSnippets))]
    private DetailTab _selectedTab = DetailTab.Preview;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCopyFeedback))]
    private string? _copyFeedback;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PresentVariantId))]
    private bool _isPresentationMode;

    [ObservableProperty]
    private bool _isFavorite;

    public ComponentDetailViewModel(
        IComponentMetadataService metadata,
        ISnippetRepository snippets,
        ISyntaxHighlighter highlighter,
        IClipboardService clipboard,
        IFileExportService files,
        TimeProvider time,
        IComponentShelf shelf)
    {
        _metadata = metadata;
        _snippets = snippets;
        _highlighter = highlighter;
        _clipboard = clipboard;
        _files = files;
        _time = time;
        _shelf = shelf;
    }

    public bool IsLoaded => Component is not null;

    public string Subtitle => Component is null
        ? string.Empty
        : $"{Labels.Category(Component.Category)} · {Labels.Count(Component.Variants.Count, "variante", "variantes")}";

    public ComponentDocs? Docs => Component?.Docs;

    public bool IsPreviewTab => SelectedTab == DetailTab.Preview;

    public bool IsCompareTab => SelectedTab == DetailTab.Compare;

    /// <summary>A comparação só faz sentido com dois níveis ou mais.</summary>
    public bool CanCompare => Variants.Count > 1;

    /// <summary>Variantes da aba Lado a lado; vazia fora dela, para não montar previews escondidos.</summary>
    public IReadOnlyList<VariantOption> CompareVariants => IsCompareTab ? Variants : [];

    public bool IsDocsTab => SelectedTab == DetailTab.Docs;

    public bool IsCodeTab => SelectedTab == DetailTab.Code;

    /// <summary>O seletor de nível só aparece onde escolhe algo: o Lado a lado mostra todos, e os Docs são do componente.</summary>
    public bool ShowsTiers => IsPreviewTab || IsCodeTab;

    /// <summary>Código do nível escolhido.</summary>
    public IReadOnlyList<CodeSnippetModel> SnippetModels =>
        _snippetModels ??= SelectedVariant?.Variant.Snippets.Select(BuildSnippet).ToArray() ?? [];

    /// <summary>O que a aba Código mostra; vazio fora dela, para não montar texto escondido.</summary>
    public IReadOnlyList<CodeSnippetModel> VisibleSnippets => IsCodeTab ? SnippetModels : [];

    /// <summary>Nível no modo Apresentar; nulo fora dele, para não montar o componente duas vezes.</summary>
    public string? PresentVariantId => IsPresentationMode ? SelectedVariant?.Id : null;

    public bool HasCopyFeedback => CopyFeedback is not null;

    /// <summary>Posição do nível na apresentação, ex.: "2 de 3".</summary>
    public string PositionText => SelectedVariant is null
        ? string.Empty
        : $"{IndexOf(SelectedVariant) + 1} de {Variants.Count}";

    private string? _link;

    public void OnNavigatedTo(IReadOnlyDictionary<string, object> parameters)
    {
        // O Shell entrega os mesmos parâmetros de novo quando uma página modal fecha por cima desta: refazer
        // tudo desmontava o preview e desfazia o nível e a aba que a pessoa escolheu.
        var link = string.Join("&", parameters.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => $"{p.Key}={p.Value}"));
        if (link == _link) return;
        _link = link;
        Show(parameters);
    }

    // Componentes por onde a pessoa passou nesta mesma página, pelo painel lateral.
    private readonly Stack<(string Id, string? Variant, DetailTab Tab)> _trail = [];

    /// <summary>Há um componente anterior nesta mesma página.</summary>
    public bool CanGoBack => _trail.Count > 0;

    /// <summary>
    /// Troca de componente sem sair da página: no painel lateral, quem vai de um para o outro não empilha uma página por
    /// clique. A aba continua a mesma, para comparar o código de dois, por exemplo.
    /// </summary>
    public void SwitchTo(IReadOnlyDictionary<string, object> parameters)
    {
        var id = parameters.TryGetValue(Routes.Params.ComponentId, out var value) ? value?.ToString() : null;
        if (id is null || id == Component?.Id) return;
        if (Component is not null) _trail.Push((Component.Id, SelectedVariant?.Id, SelectedTab));
        Show(parameters);
    }

    /// <summary>Volta ao componente anterior, no nível e na aba em que ele estava.</summary>
    public bool TryGoBack()
    {
        if (!_trail.TryPop(out var last)) return false;
        var parameters = new Dictionary<string, object> { [Routes.Params.ComponentId] = last.Id, [Routes.Params.Tab] = last.Tab.ToString() };
        if (last.Variant is not null) parameters[Routes.Params.VariantId] = last.Variant;
        Show(parameters);
        return true;
    }

    private void Show(IReadOnlyDictionary<string, object> parameters)
    {
        var id = parameters.TryGetValue(Routes.Params.ComponentId, out var value) ? value?.ToString() : null;
        var component = id is null ? null : _metadata.GetById(id);
        if (component is null)
        {
            ErrorMessage = $"Componente '{id}' não encontrado.";
            return;
        }

        ErrorMessage = null;
        Component = component;
        IsFavorite = _shelf.IsFavorite(component.Id);
        Title = component.Name;
        Variants = component.Variants.Select(v => new VariantOption(v)).ToArray();
        if (SelectedTab == DetailTab.Compare && !CanCompare) SelectedTab = DetailTab.Preview;

        var requested = parameters.TryGetValue(Routes.Params.VariantId, out var variantId) ? variantId?.ToString() : null;
        SelectVariant(Variants.FirstOrDefault(v => v.Variant.Id == requested) ?? Variants[0]);

        if (parameters.TryGetValue(Routes.Params.Tab, out var tab)
            && Enum.TryParse<DetailTab>(tab?.ToString(), ignoreCase: true, out var initialTab)
            && (initialTab != DetailTab.Compare || CanCompare))
        {
            SelectedTab = initialTab;
        }

        if (parameters.TryGetValue(Routes.Params.Present, out var present)
            && bool.TryParse(present?.ToString(), out var presenting) && presenting)
        {
            SelectedTab = DetailTab.Preview;
            IsPresentationMode = true;
        }
    }

    [RelayCommand]
    private void SelectVariant(VariantOption? option)
    {
        if (option is null) return;

        foreach (var variant in Variants) variant.IsSelected = ReferenceEquals(variant, option);
        _snippetModels = null;
        SelectedVariant = option;
        if (Component is not null) _ = _shelf.MarkSeenAsync(Component.Id, option.Variant.Id); // a volta pelo histórico abre neste nível
        OnPropertyChanged(nameof(SnippetModels));
        OnPropertyChanged(nameof(VisibleSnippets));
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task ToggleFavoriteAsync()
    {
        if (Component is null) return Task.CompletedTask;
        IsFavorite = !IsFavorite;
        return _shelf.SetFavoriteAsync(Component.Id, IsFavorite);
    }

    [RelayCommand]
    private void SelectTab(DetailTab tab) => SelectedTab = tab;

    /// <summary>RF10: esconde o entorno e mostra só o componente. Entrar sempre leva à aba Preview.</summary>
    [RelayCommand]
    private void TogglePresentation()
    {
        IsPresentationMode = !IsPresentationMode;
        if (IsPresentationMode) SelectedTab = DetailTab.Preview;
    }

    [RelayCommand]
    private void ExitPresentation() => IsPresentationMode = false;

    /// <summary>Próximo nível, voltando ao primeiro depois do último (setas, gesto, apresentação).</summary>
    [RelayCommand]
    private void NextVariant() => Step(+1);

    [RelayCommand]
    private void PreviousVariant() => Step(-1);

    private void Step(int direction)
    {
        if (Variants.Count < 2 || SelectedVariant is null) return;
        var index = (IndexOf(SelectedVariant) + direction + Variants.Count) % Variants.Count;
        SelectVariant(Variants[index]);
    }

    private int IndexOf(VariantOption option)
    {
        for (var i = 0; i < Variants.Count; i++)
        {
            if (ReferenceEquals(Variants[i], option)) return i;
        }
        return 0;
    }

    // O comando só termina quando o aviso some: sem isto, o botão ficaria bloqueado até lá.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task CopySnippetAsync(CodeSnippetModel? snippet)
    {
        if (snippet is null || snippet.IsMissing) return;

        await _clipboard.SetTextAsync(snippet.Code);
        await ShowFeedbackAsync($"{snippet.Title} copiado para a área de transferência", snippet);
    }

    // Como no copiar, o comando não bloqueia o botão. Quem impede duas janelas abertas é a marca, que sai antes do aviso.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ExportSnippetAsync(CodeSnippetModel? snippet)
    {
        if (snippet is null || snippet.IsMissing || SelectedVariant is null || _exporting) return;

        var name = SnippetFileName.For(SelectedVariant.Id, snippet.Title, snippet.Language);
        ExportResult result;
        _exporting = true;
        try
        {
            result = await _files.ExportAsync(name, snippet.Code);
        }
        finally
        {
            _exporting = false;
        }
        if (result.Outcome == ExportOutcome.Saved) await ShowFeedbackAsync($"{result.FileName ?? name} salvo");
        else if (result.Outcome == ExportOutcome.Failed) await ShowFeedbackAsync("Não deu para criar o arquivo. O botão Copiar continua funcionando.");
    }

    private async Task ShowFeedbackAsync(string text, CodeSnippetModel? copied = null)
    {
        // Um novo toque reinicia o tempo em vez de empilhar avisos.
        _feedbackCts?.Cancel();
        var cts = _feedbackCts = new CancellationTokenSource();
        CopyFeedback = text;

        // Só um botão por vez diz "Copiado". Copiar o mesmo de novo desliga e liga: o botão responde outra vez.
        if (_copied is { } last) last.IsCopied = false;
        _copied = copied;
        copied?.IsCopied = true;

        try
        {
            await Task.Delay(CopyFeedbackDuration, _time, cts.Token);
            CopyFeedback = null;
            copied?.IsCopied = false;
        }
        catch (OperationCanceledException)
        {
            // Substituído por um aviso mais novo.
        }
    }

    private CodeSnippetModel BuildSnippet(CodeSnippetRef reference)
    {
        var code = _snippets.Find(reference.SnippetId);
        return code is null
            ? CodeSnippetModel.Missing(reference)
            : new CodeSnippetModel(reference.Title, reference.Language, code, text => _highlighter.Tokenize(text, reference.Language));
    }
}

public sealed partial class VariantOption(ComponentVariant variant) : ObservableObject
{
    public ComponentVariant Variant { get; } = variant;

    public string Id => Variant.Id;

    public string Title => Variant.Title;

    public string Summary => Variant.Summary;

    public VariantTier Tier => Variant.Tier;

    public string TierText => Labels.Tier(Variant.Tier);

    public string? PackageId => Variant.PackageId;

    public IReadOnlyList<string> Highlights => Variant.Highlights;

    public bool HasHighlights => Variant.Highlights.Count > 0;

    [ObservableProperty]
    private bool _isSelected;
}

/// <summary>
/// Um trecho da aba Código. Os longos abrem só com o começo, e só o que aparece é separado em cores:
/// montar milhares de linhas coloridas de uma vez travava o celular por dezenas de segundos.
/// </summary>
public sealed partial class CodeSnippetModel(string title, CodeLanguage language, string code, Func<string, IReadOnlyList<SyntaxToken>> tokenize) : ObservableObject
{
    public const int PreviewLines = 24;
    private const int ShortLines = 36; // até aqui aparece inteiro: esconder meia dúzia de linhas não compensa

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VisibleTokens), nameof(ExpandText))]
    private bool _isExpanded;

    /// <summary>Acabou de ser copiado: o botão dele diz isso por um instante.</summary>
    [ObservableProperty]
    private bool _isCopied;

    public string Title { get; } = title;

    public CodeLanguage Language { get; } = language;

    public string Code { get; } = code;

    public int LineCount { get; } = code.AsSpan().TrimEnd().Count((char)10) + 1;

    public bool IsLong => LineCount > ShortLines;

    /// <summary>O que está à vista: o começo ou tudo, com os pedaços vizinhos da mesma cor já unidos.</summary>
    public IReadOnlyList<SyntaxToken> VisibleTokens => Join(tokenize(IsLong && !IsExpanded ? Start() : Code));

    public string ExpandText => IsExpanded ? "Mostrar menos" : $"Ver tudo ({LineCount} linhas)";

    public bool IsMissing { get; private init; }

    [RelayCommand]
    private void ToggleExpanded() => IsExpanded = !IsExpanded;

    private string Start()
    {
        var end = -1;
        for (var line = 0; line < PreviewLines; line++) end = Code.IndexOf((char)10, end + 1);
        return Code[..end].TrimEnd();
    }

    private static List<SyntaxToken> Join(IReadOnlyList<SyntaxToken> tokens)
    {
        var joined = new List<SyntaxToken>();
        foreach (var token in tokens)
        {
            // Espaço não tem cor: entra no pedaço anterior.
            if (joined.Count > 0 && (joined[^1].Kind == token.Kind || string.IsNullOrWhiteSpace(token.Text)))
                joined[^1] = joined[^1] with { Text = joined[^1].Text + token.Text };
            else joined.Add(token);
        }
        return joined;
    }

    public string LanguageText => Language == CodeLanguage.Xaml ? "XAML" : "C#";

    public static CodeSnippetModel Missing(CodeSnippetRef reference) =>
        new(reference.Title, reference.Language, $"Snippet '{reference.SnippetId}' não encontrado no código-fonte.", _ => [])
        {
            IsMissing = true,
        };
}
