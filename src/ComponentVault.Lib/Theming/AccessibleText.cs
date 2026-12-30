namespace ComponentVault.Lib.Theming;

/// <summary>O que um elemento tocável é, para quem não o vê.</summary>
public enum TouchRole
{
    None,
    Button,
    Link,

    /// <summary>Aba: troca a parte de baixo da tela.</summary>
    Tab,

    /// <summary>Uma opção entre várias, em que só uma vale.</summary>
    Choice,

    /// <summary>Caixa de marcar.</summary>
    Check,

    /// <summary>Chave de ligar e desligar.</summary>
    Toggle,

    /// <summary>Valor que se ajusta.</summary>
    Slider,
    Image,
}

/// <summary>As palavras que o leitor de tela usa. Não depende do MAUI, para os testes conferirem.</summary>
public static class AccessibleText
{
    /// <summary>O estado como se fala, na ordem em que interessa.</summary>
    public static string? State(TouchRole role, bool? isOn, bool? isOpen, string? state, string? value)
    {
        var on = (role, isOn) switch
        {
            (TouchRole.Toggle, not null) => isOn == true ? "ligado" : "desligado",
            (TouchRole.Check, _) => isOn switch { true => "marcado", false => "não marcado", null => "marcado em parte" },
            (TouchRole.Choice or TouchRole.Tab or TouchRole.Button, true) => "escolhido",
            (TouchRole.Choice, false) => "não escolhido",
            _ => null,
        };
        var open = isOpen switch { true => "aberto", false => "fechado", null => null };
        var parts = new[] { on, open, value, state }.Where(p => !string.IsNullOrWhiteSpace(p)).ToArray();
        return parts.Length == 0 ? null : string.Join(", ", parts);
    }

    /// <summary>Ícone de fonte: as fontes de ícones usam a área de uso privado do Unicode.</summary>
    public static bool IsGlyph(string? text) =>
        !string.IsNullOrEmpty(text) && text.EnumerateRunes().All(r => r.Value is >= 0xE000 and <= 0xF8FF or >= 0xF0000);
}
