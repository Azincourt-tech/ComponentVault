using ComponentVault.Lib.Controls;
using UraniumUI.Validations;

namespace ComponentVault.Lib.Showcase.Forms;

[ShowcasePreview("form.uranium")]
public partial class FormUraniumPreview : ContentView
{
    // snippet:form.uranium.code
    private readonly SignUpServer _server = new(TimeProvider.System);
    private readonly TripRequest _trip = new() { Destination = "Lençóis" };
    private CancellationTokenSource? _checking;

    public FormUraniumPreview()
    {
        InitializeComponent();
        // Só roda com todas as regras certas.
        SignUpView.SubmitCommand = new Command(() => SignUpStatus.Text = "Cadastro enviado.");
        if (CpfField.EntryView is InputView entry) Masked.SetMask(entry, TextMask.Cpf);

        ServerView.ValidationHandler = CheckUserAsync;
        ServerView.SubmitCommand = new Command(() => ServerStatus.Text = $"{UserField.Text} é seu.");

        TripView.Source = _trip;
        TripView.SubmitCommand = new Command(() =>
            TripStatus.Text = $"{_trip.Destination}, {_trip.Travelers} em {_trip.Cabin}, {_trip.Departure:dd/MM}{(_trip.Luggage ? ", com bagagem" : "")}.");
    }

    // O PropertyError vai para o campo que tem o mesmo ValidationPath; o Error comum vira resumo no alto.
    private async Task<FormValidationResult> CheckUserAsync(FormValidationContext context)
    {
        ServerStatus.Text = "Perguntando ao servidor…";
        var free = await _server.IsFreeAsync(UserField.Text ?? "", context.CancellationToken);
        ServerStatus.Text = "";
        return free ? FormValidationResult.Success() : FormValidationResult.PropertyError("UserName", "Esse nome já tem dono.");
    }

    // O IsSubmitButton não aceita cancelamento: para isso, o envio é chamado pelo código.
    private async void OnServerSubmit(object? sender, EventArgs e)
    {
        _checking?.Dispose();
        _checking = new CancellationTokenSource();
        await ServerView.SubmitAsync(_checking.Token);
        if (_checking.IsCancellationRequested) ServerStatus.Text = "Cancelado.";
    }

    private void OnServerCancel(object? sender, EventArgs e) => _checking?.Cancel();
    // /snippet:form.uranium.code
}
