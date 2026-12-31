using CommunityToolkit.Mvvm.ComponentModel;
using ComponentVault.Core.Models;
using ComponentVault.Core.Presentation;

namespace ComponentVault.Core.ViewModels;

/// <summary>Projeção de um componente para cards e linhas de lista (Home e Catálogo).</summary>
public sealed partial class ComponentCardModel(ComponentItem item, bool isNew) : ObservableObject
{
    [ObservableProperty]
    private bool _isFavorite;

    public ComponentItem Item { get; } = item;

    public string Id => Item.Id;

    public string Name => Item.Name;

    public string? Icon => Item.Icon;

    public string Summary => Item.Summary;

    public bool IsNew { get; } = isNew;

    /// <summary>A linha inteira para o leitor de tela, que para nela uma vez só.</summary>
    public string SpokenName => string.Join(". ", new[] { IsNew ? $"{Name}, novo" : Name, Summary.TrimEnd('.'), HasMatchedProperty ? $"Propriedade {MatchedProperty}" : null }.OfType<string>());

    public string CategoryText => Labels.Category(Item.Category);

    public string VariantCountText => Labels.Count(Item.Variants.Count, "variante", "variantes");

    /// <summary>A propriedade que fez a busca trazer este componente, quando o nome e o resumo não dizem por quê.</summary>
    public string? MatchedProperty { get; init; }

    public bool HasMatchedProperty => MatchedProperty is not null;

    /// <summary>Ex.: "Base · Estilizado · Biblioteca". Sem o "MAUI" do primeiro nível, para a coluna ficar curta.</summary>
    public string TiersText => string.Join(" · ", Item.Variants.Select(v => v.Tier).Distinct().Select(t => t == VariantTier.Base ? "Base" : Labels.Tier(t)));

    public string TagsText => string.Join(" · ", Item.Tags.Take(3));
}
