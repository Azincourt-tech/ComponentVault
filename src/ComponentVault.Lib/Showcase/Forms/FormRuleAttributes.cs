using System.ComponentModel.DataAnnotations;

namespace ComponentVault.Lib.Showcase.Forms;

// snippet:form.attributes
/// <summary>
/// Liga as regras ao <c>ObservableValidator</c>: basta <c>[Cpf]</c> em cima da propriedade. Vazio passa,
/// porque ser obrigatório é outra regra (<c>[Required]</c>), com outra frase.
/// </summary>
public abstract class FormRuleAttribute : ValidationAttribute
{
    protected abstract string? Problem(string text, ValidationContext context);

    protected override ValidationResult? IsValid(object? value, ValidationContext context) =>
        value is string text && !string.IsNullOrWhiteSpace(text) && Problem(text.Trim(), context) is { } problem
            ? new ValidationResult(problem, [context.MemberName ?? ""])
            : ValidationResult.Success;

    // O relógio vem do serviço que a ViewModel entrega à validação: o teste congela o dia de hoje.
    protected static DateOnly Today(ValidationContext context) =>
        DateOnly.FromDateTime((context.GetService(typeof(TimeProvider)) as TimeProvider ?? TimeProvider.System).GetLocalNow().DateTime);
}

public sealed class FullNameAttribute : FormRuleAttribute
{
    protected override string? Problem(string text, ValidationContext context) => FormRules.FullName(text);
}

public sealed class CpfAttribute : FormRuleAttribute
{
    protected override string? Problem(string text, ValidationContext context) => FormRules.Cpf(text);
}

public sealed class MobileAttribute : FormRuleAttribute
{
    protected override string? Problem(string text, ValidationContext context) => FormRules.Mobile(text);
}

public sealed class CepAttribute : FormRuleAttribute
{
    protected override string? Problem(string text, ValidationContext context) => FormRules.Cep(text);
}

/// <summary>O <c>[EmailAddress]</c> do .NET só procura um @ no meio: "ana@gmail" passa. Este pede o final.</summary>
public sealed class EmailAttribute : FormRuleAttribute
{
    protected override string? Problem(string text, ValidationContext context) => FormRules.Email(text);
}

public sealed class BirthDateAttribute(int minimumAge) : FormRuleAttribute
{
    public int MinimumAge => minimumAge;

    protected override string? Problem(string text, ValidationContext context) => FormRules.BirthDate(text, Today(context), minimumAge);
}

public sealed class StrongPasswordAttribute : FormRuleAttribute
{
    protected override string? Problem(string text, ValidationContext context) => PasswordCheck.Of(text).Problem;
}
// /snippet:form.attributes
