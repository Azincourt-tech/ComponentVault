using CommunityToolkit.Maui.Behaviors;
using CommunityToolkit.Mvvm.Input;
using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Forms;

[ShowcasePreview("form.toolkit")]
public partial class FormToolkitPreview : ContentView
{
    private readonly SignUpServer _server = new(TimeProvider.System);

    public FormToolkitPreview()
    {
        InitializeComponent();
        OnMomentChanged(this, 0);
    }

    // snippet:form.toolkit.code
    private void OnMomentChanged(object? sender, int index)
    {
        MomentRule.Flags = index switch
        {
            // Voltar ao campo limpa o erro, para a pessoa corrigir sem ser cobrada a cada letra.
            0 => ValidationFlags.ValidateOnUnfocused | ValidationFlags.ForceMakeValidWhenFocused,
            1 => ValidationFlags.ValidateOnValueChanged,
            _ => ValidationFlags.None, // só pelo ForceValidateCommand
        };
        MomentRule.IsValid = true;
    }

    // O comando recebe o texto de quando a pessoa parou. Digitar de novo cancela a pergunta anterior.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task FindUserAsync(string name, CancellationToken token)
    {
        UserStatus.Text = "Procurando…";
        UserStatus.SetThemeColor(Label.TextColorProperty, "InkSecondary");
        try
        {
            var free = await _server.IsFreeAsync(name, token);
            UserStatus.Text = free ? $"{name} está livre." : $"{name} já tem dono.";
            UserStatus.SetThemeColor(Label.TextColorProperty, free ? "SuccessText" : "DangerText");
        }
        catch (OperationCanceledException) { /* a pessoa voltou a digitar */ }
    }

    private void OnUserTyping(object? sender, TextChangedEventArgs e)
    {
        FindUserCommand.Cancel();
        UserStatus.Text = e.NewTextValue.Length < 3 ? "A partir de 3 letras." : "Esperando você parar…";
        UserStatus.SetThemeColor(Label.TextColorProperty, "InkSecondary");
    }

    private void OnAgencyFull(object? sender, EventArgs e) => AccountEntry.Focus();

    private void OnAccountFull(object? sender, EventArgs e) => OwnerEntry.Focus();

    private void OnReserve(object? sender, EventArgs e) => ReserveButton.Text = "Mesa reservada";
    // /snippet:form.toolkit.code
}
