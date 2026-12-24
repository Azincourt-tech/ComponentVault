namespace ComponentVault.Lib.Controls;

/// <summary>
/// O que um formulário precisa de um campo: saber quando o foco entra e sai, levar o foco até ele e
/// mostrar um erro. O <see cref="VaultTextField"/> e o campo de rótulo flutuante seguem o mesmo contrato.
/// </summary>
public interface IFormField
{
    event EventHandler<FocusEventArgs>? InputFocusChanged;

    bool IsInputFocused { get; }

    /// <summary>Mensagem de erro embaixo do campo. Nulo ou vazio: sem erro.</summary>
    string? Error { get; set; }

    /// <summary>Mostra a marca de campo certo.</summary>
    bool IsApproved { get; set; }

    void FocusInput();
}
