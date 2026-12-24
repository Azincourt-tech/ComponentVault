using System.ComponentModel;
using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Forms;

[ShowcasePreview("form.custom")]
public partial class FormCustomPreview : ContentView
{
    private readonly CardForm _card = new();
    private readonly SignUpForm _steps = new();

    public FormCustomPreview()
    {
        InitializeComponent();
        Payment.BindingContext = _card;
        StepsCard.BindingContext = _steps;
        CodeField.InputFocusChanged += (_, focus) => Card.ShowBack(focus.IsFocused);
        ShowAmount();
    }

    // snippet:form.custom.code
    private async void OnPay(object? sender, EventArgs e)
    {
        if (ErrorFor.ShowAll(Payment) is { } first)
        {
            await ErrorFor.GoToAsync(first);
            return;
        }

        CodeField.Unfocus();
        PayButton.State = MorphState.Busy;
        var paying = _card.PayCommand.ExecuteAsync(null);
        await paying;
        var paid = _card.PayCommand.ExecutionTask is Task<bool> { IsCompletedSuccessfully: true, Result: true };
        PayButton.State = paid ? MorphState.Done : MorphState.Ready;
        if (!paid) return;
        await Task.Delay(2200);
        PayButton.State = MorphState.Ready; // só na vitrine: volta para dar para ver de novo
    }

    private void OnCancelPay(object? sender, EventArgs e) => _card.PayCancelCommand.Execute(null);
    // /snippet:form.custom.code

    private void OnSampleCard(object? sender, EventArgs e)
    {
        var amex = ((Button)sender!).Text == "Amex";
        _card.Number = ((Button)sender!).Text switch
        {
            "Visa" => "4111 1111 1111 1111",
            "Mastercard" => "5555 5555 5555 4444",
            "Amex" => "3782 822463 10005",
            _ => "6362 9700 0045 7013",
        };
        (_card.Holder, _card.Expiry, _card.Code) = ("Marina A Prado", $"08/{DateTime.Today.Year % 100 + 3}", amex ? "1234" : "123");
    }

    // snippet:form.custom.steps.code
    // A revisão é montada ao abrir, com o que está na ViewModel agora.
    private void OnStepOpened(object? sender, int step)
    {
        if (step != 2) return;
        Summary.Clear();
        foreach (var (name, value) in new[] { ("Nome", _steps.Name), ("CPF", _steps.Cpf), ("E-mail", _steps.Email), ("Celular", _steps.Mobile) })
        {
            var label = new Label { Text = name };
            label.SetDynamicResource(StyleProperty, "BodySmall");
            var text = new Label { Text = value };
            text.SetDynamicResource(StyleProperty, "Body");
            Summary.Add(new VerticalStackLayout { Padding = new Thickness(0, 8), Spacing = 2, Children = { label, text } });
        }
    }

    private async void OnStepsFinished(object? sender, EventArgs e)
    {
        StepsStatus.Text = $"Enviado. {_steps.Name.Split(' ')[0]}, confira o seu e-mail.";
        Haptics.Confirm();
        _steps.ClearCommand.Execute(null);
        ErrorFor.Reset(StepsCard);
        await Wizard.RestartAsync();
    }
    // /snippet:form.custom.steps.code

    // snippet:form.custom.money.code
    private const long Least = 5_00, Balance = 1_250_00;

    private void OnAmountChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MoneyField.Cents)) ShowAmount();
    }

    private void ShowAmount()
    {
        var (text, color) = Amount.Cents switch
        {
            0 => ($"Saldo de R$ {MoneyInput.Format(Balance)}. Mínimo de R$ {MoneyInput.Format(Least)}.", "InkSecondary"),
            < Least => ($"O mínimo é R$ {MoneyInput.Format(Least)}.", "DangerText"),
            > Balance => ($"Faltam R$ {MoneyInput.Format(Amount.Cents - Balance)} no saldo.", "DangerText"),
            _ => ($"Sobram R$ {MoneyInput.Format(Balance - Amount.Cents)} no saldo.", "InkSecondary"),
        };
        AmountNote.Text = text;
        AmountNote.SetThemeColor(Label.TextColorProperty, color);
    }

    private void OnAddAmount(object? sender, EventArgs e)
    {
        var digits = FormRules.Digits(((Button)sender!).Text);
        Amount.Cents = digits.Length == 0 ? 0 : Math.Min(Amount.Cents + long.Parse(digits) * 100, 999_999_999);
    }
    // /snippet:form.custom.money.code
}
