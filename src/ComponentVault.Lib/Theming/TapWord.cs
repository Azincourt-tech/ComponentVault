using System.Text.RegularExpressions;

namespace ComponentVault.Lib.Theming;

/// <summary>
/// Uma instrução escrita para o celular ("Toque em Enviar") dita como se faz no Windows, com o mouse ("Clique em Enviar").
/// Só para as frases do código: no XAML, use <c>OnPlatform</c>. Nome de gesto ("Toque longo") não passa por aqui.
/// </summary>
public static partial class TapWord
{
    public static string Say(string phrase) => Say(phrase, OperatingSystem.IsWindows());

    public static string Say(string phrase, bool mouse) => !mouse ? phrase : Tap().Replace(phrase, found => found.Value switch
    {
        "Toque" => "Clique",
        "toque" => "clique",
        "toques" => "cliques",
        "tocar" => "clicar",
        _ => "clica",
    });

    [GeneratedRegex(@"\b(Toque|toques?|tocar|toca)\b")]
    private static partial Regex Tap();
}
