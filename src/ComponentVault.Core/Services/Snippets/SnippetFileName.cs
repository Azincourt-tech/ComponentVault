using System.Globalization;
using System.Text;
using ComponentVault.Core.Models;

namespace ComponentVault.Core.Services.Snippets;

/// <summary>
/// Nome do arquivo de um trecho. Um controle inteiro leva o nome do próprio arquivo ("HoldButton.cs"); um pedaço, o nível
/// de onde saiu e, quando há mais de um, o que ele mostra.
/// </summary>
public static class SnippetFileName
{
    private const string Control = "Controle (";

    /// <param name="variantId">Nível de onde o trecho saiu (ex.: "button.styled").</param>
    /// <param name="title">Título na aba Código. "Uso" é o de quase todos e não diz nada: fica de fora.</param>
    public static string For(string variantId, string title, CodeLanguage language)
    {
        if (title.StartsWith(Control, StringComparison.Ordinal)) return title[Control.Length..].TrimEnd(')');

        // "A tela (Previews.cs)": o que está entre parênteses é o arquivo de onde o pedaço saiu, e não o que ele é.
        var paren = title.IndexOf(" (", StringComparison.Ordinal);
        var name = Slug(paren > 0 ? title[..paren] : title);
        var start = variantId.Replace('.', '-');
        return $"{(name is "" or "uso" ? start : $"{start}-{name}")}.{(language == CodeLanguage.Xaml ? "xaml" : "cs")}";
    }

    // Só letras sem acento, números e hífens: o nome vale em qualquer sistema e em qualquer app que o receba.
    private static string Slug(string text)
    {
        var slug = new StringBuilder();
        foreach (var c in text.ToLowerInvariant().Normalize(NormalizationForm.FormD))
        {
            if (char.IsAsciiLetterOrDigit(c)) slug.Append(c);
            else if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && slug.Length > 0 && slug[^1] != '-') slug.Append('-');
        }
        return slug.ToString().TrimEnd('-');
    }
}
