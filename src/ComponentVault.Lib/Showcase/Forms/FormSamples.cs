using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Forms;

// snippet:form.mvvm.typing
/// <summary>Uma propriedade com várias regras. O <c>[NotifyDataErrorInfo]</c> confere todas a cada tecla.</summary>
public partial class UserNameForm : ObservableValidator
{
    [ObservableProperty, NotifyDataErrorInfo]
    [Required(ErrorMessage = "Escolha um nome de usuário.")]
    [MinLength(4, ErrorMessage = "Use 4 caracteres ou mais.")]
    [RegularExpression("^[a-z0-9_]*$", ErrorMessage = "Só letras minúsculas, números e _.")]
    [DeniedValues("admin", "root", ErrorMessage = "Esse nome é reservado.")]
    public partial string UserName { get; set; } = "";

    public UserNameForm() => ErrorsChanged += (_, _) => OnPropertyChanged(nameof(Problems));

    /// <summary>Um erro por linha: o <c>GetErrors</c> devolve todos, e não só o primeiro.</summary>
    public string Problems => string.Join("\n", GetErrors(nameof(UserName)).Select(error => error.ErrorMessage));
}
// /snippet:form.mvvm.typing

// snippet:form.mvvm.canexecute
/// <summary>
/// O botão habilita sozinho: cada propriedade avisa o comando que mudou, e o comando pergunta de novo
/// se já pode. A primeira conferência é no construtor, porque sem ela o formulário vazio não tem erro.
/// </summary>
public partial class ContactForm : ObservableValidator
{
    public ContactForm() => ValidateAllProperties();

    [ObservableProperty, NotifyDataErrorInfo]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [Required(ErrorMessage = "Informe o CPF."), Cpf]
    public partial string Cpf { get; set; } = "";

    [ObservableProperty, NotifyDataErrorInfo]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [Required(ErrorMessage = "Informe o celular."), Mobile]
    public partial string Mobile { get; set; } = "";

    [ObservableProperty]
    public partial string Status { get; private set; } = "O botão espera os dois campos.";

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save() => Status = "Contato salvo.";

    private bool CanSave() => !HasErrors;
}
// /snippet:form.mvvm.canexecute

// snippet:form.mvvm.cancel
/// <summary>
/// Envio que dá para cancelar. O <c>IncludeCancelCommand</c> gera o <c>SendCancelCommand</c>, e o próprio
/// comando desabilita o botão enquanto roda: tocar duas vezes não envia duas vezes.
/// </summary>
public partial class UploadForm(TimeProvider clock) : ObservableObject
{
    private int _attempts;

    public UploadForm() : this(TimeProvider.System) { }

    [ObservableProperty]
    public partial double Progress { get; private set; }

    [ObservableProperty]
    public partial string Status { get; private set; } = "Pronto para enviar.";

    /// <summary>A primeira tentativa cai no meio, para mostrar o erro e o "tentar de novo".</summary>
    [ObservableProperty]
    public partial bool FailsFirst { get; set; }

    [RelayCommand(IncludeCancelCommand = true)]
    private async Task SendAsync(CancellationToken token)
    {
        _attempts++;
        try
        {
            for (var step = 1; step <= 20; step++)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(150), clock, token);
                if (FailsFirst && _attempts % 2 == 1 && step == 12) throw new HttpRequestException("Sem rede.");
                (Progress, Status) = (step / 20d, $"Enviando, {step * 5}%");
            }
            Status = "Enviado.";
        }
        catch (OperationCanceledException)
        {
            (Progress, Status) = (0, "Cancelado. Nada foi enviado.");
        }
        catch (HttpRequestException)
        {
            (Progress, Status) = (0, TapWord.Say("A conexão caiu. Toque em Enviar para tentar de novo."));
        }
    }
}
// /snippet:form.mvvm.cancel

// snippet:form.mvvm.cross
/// <summary>Uma regra que olha dois campos: mudar um confere o outro de novo.</summary>
public partial class PriceRangeForm : ObservableValidator
{
    [ObservableProperty, NotifyDataErrorInfo]
    [CustomValidation(typeof(PriceRangeForm), nameof(CheckOrder))]
    public partial string Minimum { get; set; } = "50";

    [ObservableProperty, NotifyDataErrorInfo]
    [CustomValidation(typeof(PriceRangeForm), nameof(CheckOrder))]
    public partial string Maximum { get; set; } = "200";

    partial void OnMinimumChanged(string value) => ValidateProperty(Maximum, nameof(Maximum));

    partial void OnMaximumChanged(string value) => ValidateProperty(Minimum, nameof(Minimum));

    public static ValidationResult? CheckOrder(string value, ValidationContext context)
    {
        var form = (PriceRangeForm)context.ObjectInstance;
        if (!int.TryParse(value, out _)) return new("Use só números.", [context.MemberName!]);
        if (!int.TryParse(form.Minimum, out var minimum) || !int.TryParse(form.Maximum, out var maximum) || minimum <= maximum)
            return ValidationResult.Success;
        return new(context.MemberName == nameof(Minimum) ? "Passou do máximo." : "Ficou abaixo do mínimo.", [context.MemberName!]);
    }
}
// /snippet:form.mvvm.cross

// snippet:form.mvvm.tryset
/// <summary>
/// O <c>TrySetProperty</c> recusa o valor errado: a propriedade fica com o último que valia. Serve para
/// um ajuste que o resto da tela já está usando, como a quantidade no carrinho.
/// </summary>
public class QuantityForm : ObservableValidator
{
    private int _quantity = 2;

    [Range(1, 10, ErrorMessage = "De 1 a 10 por pedido.")]
    public int Quantity => _quantity;

    /// <summary>Devolve o erro, ou nulo quando o valor entrou.</summary>
    public string? Try(string? text)
    {
        if (!int.TryParse(text, out var value)) return "Digite um número.";
        return TrySetProperty(ref _quantity, value, out var errors, nameof(Quantity)) ? null : errors.First().ErrorMessage;
    }
}
// /snippet:form.mvvm.tryset

// snippet:form.mvvm.all
/// <summary>Conferir tudo de uma vez, contar os erros e começar de novo sem apagar o que foi digitado.</summary>
public partial class ReviewForm : ObservableValidator
{
    [ObservableProperty]
    [Required(ErrorMessage = "Dê um nome à lista.")]
    public partial string Title { get; set; } = "";

    [ObservableProperty]
    [Required(ErrorMessage = "Informe o e-mail."), Email]
    public partial string Email { get; set; } = "ana@gmail";

    [ObservableProperty]
    public partial string Status { get; private set; } = "Sem [NotifyDataErrorInfo], nada é conferido ao digitar.";

    [RelayCommand]
    private void Review()
    {
        ValidateAllProperties();
        var count = GetErrors().Count();
        Status = count == 0 ? "Tudo certo." : count == 1 ? "1 erro." : $"{count} erros.";
    }

    [RelayCommand]
    private void Forget()
    {
        ClearErrors(); // com um nome, limpa só aquela propriedade
        Status = "Erros apagados. O que foi digitado continua.";
    }
}
// /snippet:form.mvvm.all

// snippet:form.mvvm.annotations
/// <summary>As regras que já vêm no .NET, com um valor que surpreende em cada uma.</summary>
public sealed record AnnotationSample(string Code, ValidationAttribute Rule, string Example, string Note)
{
    public static readonly IReadOnlyList<AnnotationSample> All =
    [
        new("[EmailAddress]", new EmailAddressAttribute(), "ana@gmail", "Só procura um @ no meio: falta o .com e passa."),
        new("[Phone]", new PhoneAttribute(), "1", "Aceita qualquer sequência de números, até um só."),
        new("[Url]", new UrlAttribute(), "exemplo.com", "Pede http://, https:// ou ftp:// no começo."),
        new("[CreditCard]", new CreditCardAttribute(), "4111 1111 1111 1111", "Confere o último número (Luhn), mas não o tamanho nem a bandeira."),
        new("[StringLength(10, MinimumLength = 3)]", new StringLengthAttribute(10) { MinimumLength = 3 }, "ab", "Mínimo e máximo na mesma regra."),
        new("[Range(1, 100)]", new RangeAttribute(1, 100), "101", "Também aceita datas e decimais, com o tipo no primeiro argumento."),
        new("[RegularExpression(\"[A-Z]{3}[0-9][A-Z0-9][0-9]{2}\")]", new RegularExpressionAttribute("[A-Z]{3}[0-9][A-Z0-9][0-9]{2}"), "ABC1D23", "Compara o texto inteiro, sem precisar de ^ e $."),
        new("[AllowedValues(\"P\", \"M\", \"G\")]", new AllowedValuesAttribute("P", "M", "G"), "GG", "Só os valores da lista. O DeniedValues faz o contrário."),
        new("[Base64String]", new Base64StringAttribute(), "dHJpbGhh", "Texto codificado, como o de um anexo."),
    ];

    /// <summary>Para o .NET, campo vazio passa em quase todas: só o <c>[Required]</c> e o <c>[AllowedValues]</c> reclamam.</summary>
    public bool Accepts(string? text)
    {
        try { return Rule.IsValid(string.IsNullOrEmpty(text) ? null : text); }
        catch (Exception error) when (error is FormatException or ArgumentException or OverflowException) { return false; } // [Range] com letras
    }
}
// /snippet:form.mvvm.annotations

// snippet:form.card.viewmodel
/// <summary>O pagamento: a bandeira muda a máscara, o tamanho do código e o desenho do cartão.</summary>
public partial class CardForm : ObservableValidator
{
    private readonly TimeProvider _clock;

    public CardForm() : this(TimeProvider.System) { }

    public CardForm(TimeProvider clock)
    {
        _clock = clock;
        ValidateAllProperties();
    }

    [ObservableProperty, NotifyDataErrorInfo]
    [NotifyPropertyChangedFor(nameof(Brand))]
    [Required(ErrorMessage = "Informe o número do cartão.")]
    [CustomValidation(typeof(CardForm), nameof(Check))]
    public partial string Number { get; set; } = "";

    [ObservableProperty, NotifyDataErrorInfo]
    [Required(ErrorMessage = "Informe o nome impresso no cartão.")]
    public partial string Holder { get; set; } = "";

    [ObservableProperty, NotifyDataErrorInfo]
    [Required(ErrorMessage = "Informe a validade.")]
    [CustomValidation(typeof(CardForm), nameof(Check))]
    public partial string Expiry { get; set; } = "";

    [ObservableProperty, NotifyDataErrorInfo]
    [Required(ErrorMessage = "Informe o código.")]
    [CustomValidation(typeof(CardForm), nameof(Check))]
    public partial string Code { get; set; } = "";

    public CardBrand Brand => CardRules.Brand(Number);

    // De Visa para Amex, o código passa de 3 para 4 números: o que já estava digitado é conferido de novo.
    partial void OnNumberChanged(string value) => ValidateProperty(Code, nameof(Code));

    public static ValidationResult? Check(string text, ValidationContext context)
    {
        if (string.IsNullOrWhiteSpace(text)) return ValidationResult.Success; // o [Required] já reclama
        var form = (CardForm)context.ObjectInstance;
        var problem = context.MemberName switch
        {
            nameof(Number) => CardRules.Number(text),
            nameof(Expiry) => CardRules.Expiry(text, DateOnly.FromDateTime(form._clock.GetLocalNow().DateTime)),
            _ => CardRules.Code(text, form.Brand),
        };
        return problem is null ? ValidationResult.Success : new(problem, [context.MemberName!]);
    }

    [RelayCommand(IncludeCancelCommand = true)]
    private async Task<bool> PayAsync(CancellationToken token)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(2.6), _clock, token);
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
}
// /snippet:form.card.viewmodel
