using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ComponentVault.Lib.Showcase.Forms;

// snippet:form.signup.viewmodel
/// <summary>
/// O cadastro inteiro numa ViewModel: cada propriedade carrega as próprias regras, e o
/// <c>ObservableValidator</c> guarda o que está errado em cada uma. A tela só mostra.
/// </summary>
public partial class SignUpForm : ObservableValidator
{
    // Os obrigatórios, na ordem da tela, com o nome que a pessoa conhece. O complemento não entra.
    private static readonly (string Property, string Label)[] Required =
    [
        (nameof(Name), "nome"), (nameof(Cpf), "CPF"), (nameof(Birth), "nascimento"), (nameof(Mobile), "celular"),
        (nameof(Email), "e-mail"), (nameof(Cep), "CEP"), (nameof(City), "cidade"), (nameof(Street), "rua"),
        (nameof(Number), "número"), (nameof(Password), "senha"), (nameof(Confirmation), "confirmação da senha"), (nameof(Terms), "termos"),
    ];

    private readonly SignUpServer _server;
    private readonly HashSet<string> _taken = new(StringComparer.OrdinalIgnoreCase);

    public SignUpForm() : this(TimeProvider.System) { }

    /// <param name="clock">Vai para as regras pelo <c>ValidationContext</c>: a idade depende do dia de hoje.</param>
    public SignUpForm(TimeProvider clock) : base(new ClockService(clock), null)
    {
        _server = new SignUpServer(clock);
        ErrorsChanged += OnErrorsChanged;
        ValidateAllProperties(); // sem isto, o formulário vazio diz que não tem erro
    }

    [ObservableProperty, NotifyDataErrorInfo]
    [Required(ErrorMessage = "Informe seu nome."), FullName]
    public partial string Name { get; set; } = "";

    [ObservableProperty, NotifyDataErrorInfo]
    [Required(ErrorMessage = "Informe o CPF."), Cpf]
    public partial string Cpf { get; set; } = "";

    [ObservableProperty, NotifyDataErrorInfo]
    [Required(ErrorMessage = "Informe quando você nasceu."), BirthDate(18)]
    public partial string Birth { get; set; } = "";

    [ObservableProperty, NotifyDataErrorInfo]
    [NotifyPropertyChangedFor(nameof(EmailSuggestion))]
    [Required(ErrorMessage = "Informe o e-mail."), Email]
    [CustomValidation(typeof(SignUpForm), nameof(CheckTaken))]
    public partial string Email { get; set; } = "";

    [ObservableProperty, NotifyDataErrorInfo]
    [Required(ErrorMessage = "Informe o celular."), Mobile]
    public partial string Mobile { get; set; } = "";

    [ObservableProperty, NotifyDataErrorInfo]
    [Required(ErrorMessage = "Informe o CEP."), Cep]
    public partial string Cep { get; set; } = "";

    [ObservableProperty, NotifyDataErrorInfo]
    [Required(ErrorMessage = "Informe a rua.")]
    public partial string Street { get; set; } = "";

    [ObservableProperty, NotifyDataErrorInfo]
    [Required(ErrorMessage = "Informe o número, ou S/N.")]
    public partial string Number { get; set; } = "";

    [ObservableProperty]
    public partial string Complement { get; set; } = "";

    [ObservableProperty, NotifyDataErrorInfo]
    [Required(ErrorMessage = "Informe a cidade.")]
    public partial string City { get; set; } = "";

    [ObservableProperty, NotifyDataErrorInfo]
    [NotifyPropertyChangedFor(nameof(PasswordCheck))]
    [Required(ErrorMessage = "Crie uma senha."), StrongPassword]
    public partial string Password { get; set; } = "";

    [ObservableProperty, NotifyDataErrorInfo]
    [Required(ErrorMessage = "Repita a senha.")]
    [Compare(nameof(Password), ErrorMessage = "As senhas estão diferentes.")]
    public partial string Confirmation { get; set; } = "";

    [ObservableProperty, NotifyDataErrorInfo]
    [AllowedValues(true, ErrorMessage = "É preciso aceitar os termos.")]
    public partial bool Terms { get; set; }

    [ObservableProperty]
    public partial bool News { get; set; }

    /// <summary>O que o último envio deu: vazio enquanto não houve nenhum.</summary>
    [ObservableProperty]
    public partial string? Failure { get; private set; }

    [ObservableProperty]
    public partial bool IsDone { get; private set; }

    public string? EmailSuggestion => FormRules.SuggestEmail(Email);

    public PasswordCheck PasswordCheck => PasswordCheck.Of(Password);

    public int Ready => Required.Count(item => FirstError(item.Property) is null);

    public int Total => Required.Length;

    public double Progress => (double)Ready / Total;

    /// <summary>Os campos que ainda impedem o envio, na ordem da tela.</summary>
    public IReadOnlyList<string> Pending => [.. Required.Where(item => FirstError(item.Property) is not null).Select(item => item.Property)];

    /// <summary>"Faltam CPF, e-mail e mais 3.": o botão nunca fica sem explicação.</summary>
    public string PendingText
    {
        get
        {
            var labels = Required.Where(item => FirstError(item.Property) is not null).Select(item => item.Label).ToList();
            return labels.Count switch
            {
                0 => "Tudo certo para enviar.",
                1 => $"Falta {labels[0]}.",
                2 or 3 => $"Faltam {string.Join(", ", labels.SkipLast(1))} e {labels[^1]}.",
                _ => $"Faltam {labels[0]}, {labels[1]} e mais {labels.Count - 2}.",
            };
        }
    }

    public string? FirstError(string property) => GetErrors(property).FirstOrDefault()?.ErrorMessage;

    // Trocar a senha depois de confirmar deixa a confirmação velha: ela é conferida de novo.
    partial void OnPasswordChanged(string value) => ValidateProperty(Confirmation, nameof(Confirmation));

    partial void OnCepChanged(string value)
    {
        FindAddressCommand.Cancel(); // o CEP mudou: a busca anterior não interessa mais
        if (FormRules.Cep(value) is null) FindAddressCommand.Execute(null);
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task FindAddressAsync(CancellationToken token)
    {
        try
        {
            var address = await _server.FindAddressAsync(Cep, token);
            City = address.City;
            if (address.Street.Length > 0) Street = address.Street;
        }
        catch (OperationCanceledException) { /* outra busca começou */ }
    }

    // snippet:form.signup.send
    /// <summary>O <c>IncludeCancelCommand</c> cria o <c>SendCancelCommand</c>, que só habilita durante o envio.</summary>
    [RelayCommand(IncludeCancelCommand = true)]
    private async Task SendAsync(CancellationToken token)
    {
        Failure = null;
        ValidateAllProperties();
        if (HasErrors) return; // a tela mostra os erros e leva ao primeiro

        try
        {
            await _server.SendAsync(Email, token);
            IsDone = true;
        }
        catch (EmailTakenException)
        {
            // Só o servidor sabe disso. A recusa entra na regra do campo e aparece embaixo dele.
            _taken.Add(Email);
            ValidateProperty(Email, nameof(Email));
        }
        catch (HttpRequestException)
        {
            Failure = "Sem conexão. O que você digitou continua aqui: tente de novo.";
        }
        catch (OperationCanceledException)
        {
            Failure = "Envio cancelado. Nada foi criado.";
        }
    }

    public static ValidationResult? CheckTaken(string email, ValidationContext context) =>
        ((SignUpForm)context.ObjectInstance)._taken.Contains(email)
            ? new ValidationResult("Esse e-mail já tem cadastro.", [nameof(Email)])
            : ValidationResult.Success;
    // /snippet:form.signup.send

    [RelayCommand]
    private void AcceptSuggestion() => Email = EmailSuggestion ?? Email;

    /// <summary>Dados inventados, para ver o formulário pronto sem digitar tudo.</summary>
    [RelayCommand]
    private void FillExample() => Fill("Marina Alves Prado", "529.982.247-25", "14/03/1994", "marina@example.com",
        "(11) 98765-4321", "01310-100", "1578", "Trilha#2026", "Trilha#2026", true);

    [RelayCommand]
    private void Clear()
    {
        _taken.Clear();
        Fill("", "", "", "", "", "", "", "", "", false);
        (Street, City, Complement, News, Failure, IsDone) = ("", "", "", false, null, false);
    }

    private void Fill(string name, string cpf, string birth, string email, string mobile, string cep, string number,
        string password, string confirmation, bool terms)
    {
        (Name, Cpf, Birth, Email, Mobile, Cep) = (name, cpf, birth, email, mobile, cep);
        (Number, Password, Confirmation, Terms) = (number, password, confirmation, terms);
    }

    private void OnErrorsChanged(object? sender, DataErrorsChangedEventArgs e)
    {
        OnPropertyChanged(nameof(Ready));
        OnPropertyChanged(nameof(Progress));
        OnPropertyChanged(nameof(Pending));
        OnPropertyChanged(nameof(PendingText));
    }

    private sealed class ClockService(TimeProvider clock) : IServiceProvider
    {
        public object? GetService(Type type) => type == typeof(TimeProvider) ? clock : null;
    }
}
// /snippet:form.signup.viewmodel

// snippet:form.signup.server
public sealed class EmailTakenException : Exception;

public readonly record struct Address(string Street, string City);

/// <summary>
/// Servidor de mentira, para os exemplos responderem como um de verdade: demora, recusa um e-mail
/// repetido (<c>repetido@example.com</c>) e cai (<c>semrede@example.com</c>).
/// </summary>
public sealed class SignUpServer(TimeProvider clock)
{
    public const string TakenEmail = "repetido@example.com";
    public const string OfflineEmail = "semrede@example.com";

    public static readonly TimeSpan SendTime = TimeSpan.FromSeconds(2.4);
    public static readonly TimeSpan SearchTime = TimeSpan.FromSeconds(0.7);

    // Uma rua conhecida por CEP. Nos outros, só o estado, que sai da faixa.
    private static readonly Dictionary<string, Address> Known = new()
    {
        ["01310100"] = new("Avenida Paulista", "São Paulo, SP"),
        ["22021001"] = new("Avenida Atlântica", "Rio de Janeiro, RJ"),
        ["70150900"] = new("Praça dos Três Poderes", "Brasília, DF"),
    };

    public async Task SendAsync(string email, CancellationToken token)
    {
        await Task.Delay(SendTime, clock, token);
        if (email.Equals(TakenEmail, StringComparison.OrdinalIgnoreCase)) throw new EmailTakenException();
        if (email.Equals(OfflineEmail, StringComparison.OrdinalIgnoreCase)) throw new HttpRequestException("Sem rede.");
    }

    public async Task<Address> FindAddressAsync(string cep, CancellationToken token)
    {
        await Task.Delay(SearchTime, clock, token);
        var digits = FormRules.Digits(cep);
        return Known.TryGetValue(digits, out var address) ? address : new("", Capital(FormRules.StateOfCep(digits)));
    }

    // CEP que não está na lista: a capital do estado serve de exemplo.
    private static string Capital(string? state) => state is null ? "" : $"{Capitals[state]}, {state}";

    private static readonly Dictionary<string, string> Capitals = new()
    {
        ["AC"] = "Rio Branco", ["AL"] = "Maceió", ["AM"] = "Manaus", ["AP"] = "Macapá", ["BA"] = "Salvador", ["CE"] = "Fortaleza",
        ["DF"] = "Brasília", ["ES"] = "Vitória", ["GO"] = "Goiânia", ["MA"] = "São Luís", ["MG"] = "Belo Horizonte",
        ["MS"] = "Campo Grande", ["MT"] = "Cuiabá", ["PA"] = "Belém", ["PB"] = "João Pessoa", ["PE"] = "Recife", ["PI"] = "Teresina",
        ["PR"] = "Curitiba", ["RJ"] = "Rio de Janeiro", ["RN"] = "Natal", ["RO"] = "Porto Velho", ["RR"] = "Boa Vista",
        ["RS"] = "Porto Alegre", ["SC"] = "Florianópolis", ["SE"] = "Aracaju", ["SP"] = "São Paulo", ["TO"] = "Palmas",
    };

    /// <summary>Nome de usuário livre? Responde depois de um tempo, como uma busca de verdade.</summary>
    public async Task<bool> IsFreeAsync(string userName, CancellationToken token)
    {
        await Task.Delay(SearchTime, clock, token);
        return !(userName.Trim().ToLowerInvariant() is "ana" or "joao" or "maria" or "marina" or "admin");
    }
}
// /snippet:form.signup.server
