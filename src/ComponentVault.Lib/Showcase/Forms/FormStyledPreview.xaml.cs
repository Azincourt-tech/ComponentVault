using System.ComponentModel;
using ComponentVault.Lib.Controls;
using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Forms;

[ShowcasePreview("form.styled")]
public partial class FormStyledPreview : ContentView
{
    // snippet:form.styled.code
    private readonly SignUpForm _form = new();

    public FormStyledPreview()
    {
        InitializeComponent();
        SignUp.BindingContext = DoneCard.BindingContext = _form;
        _form.PropertyChanged += OnFormChanged;
        TimingForm.BindingContext = new SignUpForm();
        OnTimingChanged(this, 0);
    }

    // Só a tela: mostrar os erros, levar ao primeiro e trocar o formulário pela confirmação.
    private async void OnSend(object? sender, EventArgs e)
    {
        if (await ShowProblemsAsync()) return;
        await _form.SendCommand.ExecuteAsync(null);
        if (!_form.IsDone) await ShowProblemsAsync(); // o servidor pode ter recusado um campo
    }

    private async Task<bool> ShowProblemsAsync()
    {
        if (ErrorFor.ShowAll(SignUp) is not { } first) return false;
        SemanticScreenReader.Announce(_form.PendingText);
        await ErrorFor.GoToAsync(first);
        return true;
    }

    private void OnFormChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SignUpForm.Progress))
            _ = ReducedMotion.IsOn ? ProgressLine.ProgressTo(_form.Progress, 0, Easing.Linear) : ProgressLine.ProgressTo(_form.Progress, 220, Easing.CubicOut);
        // Achou o endereço: falta só o número. Se a pessoa já foi para outro campo, o foco não é roubado.
        else if (e.PropertyName == nameof(SignUpForm.Street) && _form.Street.Length > 0 && _form.Number.Length == 0
                 && (CepField.IsInputFocused || CityField.IsInputFocused)) NumberField.FocusInput();
        else if (e.PropertyName == nameof(SignUpForm.IsDone)) _ = SwapAsync(_form.IsDone);
    }

    private async Task SwapAsync(bool done)
    {
        VisualElement before = done ? SignUp : DoneCard, after = done ? DoneCard : SignUp;
        if (!ReducedMotion.IsOn) await before.FadeToAsync(0, 120);
        (before.IsVisible, before.Opacity) = (false, 1);
        after.IsVisible = true;
        if (done) Haptics.Confirm();
        await Task.Delay(60); // o que entrou precisa de lugar no layout antes da rolagem
        await Reveal.ShowAsync(after);
        if (ReducedMotion.IsOn) return;
        (after.Opacity, after.TranslationY) = (0, 14);
        _ = after.TranslateToAsync(0, 0, 220, Easing.CubicOut);
        await after.FadeToAsync(1, 200);
    }

    private void OnTermsTapped(object? sender, TappedEventArgs e) => _form.Terms = !_form.Terms;
    // /snippet:form.styled.code

    private void OnClear(object? sender, EventArgs e)
    {
        _form.ClearCommand.Execute(null);
        ErrorFor.Reset(SignUp);
    }

    private void OnTakenExample(object? sender, EventArgs e) => Fill(SignUpServer.TakenEmail);

    private void OnOfflineExample(object? sender, EventArgs e) => Fill(SignUpServer.OfflineEmail);

    private void Fill(string email)
    {
        _form.FillExampleCommand.Execute(null);
        _form.Email = email;
    }

    // snippet:form.styled.timing.code
    private void OnTimingChanged(object? sender, int index)
    {
        ErrorFor.SetTiming(TimingField, (ErrorTiming)index);
        ErrorFor.Reset(TimingForm);
        TimingNote.Text = (ErrorTiming)index switch
        {
            ErrorTiming.OnLeave => "Digite \"ana@\" e saia do campo. Volte e corrija: o erro some na hora.",
            ErrorTiming.OnTyping => "O erro muda a cada letra, mesmo sem ter terminado. Só vale para texto curto.",
            _ => TapWord.Say("Nada aparece até tocar em Conferir. Num formulário longo, a pessoa descobre tudo no fim."),
        };
    }

    private void OnTimingSend(object? sender, EventArgs e) => ErrorFor.ShowAll(TimingForm);
    // /snippet:form.styled.timing.code

    // snippet:form.styled.masks.code
    private void OnDocumentChanged(object? sender, TextChangedEventArgs e) =>
        Tell(DocumentField, TextMask.CpfOrCnpj, FormRules.CpfOrCnpj, e.NewTextValue?.Length > 14 ? "CNPJ certo" : "CPF certo",
            "Vira CNPJ no 12º número ou na primeira letra");

    private void OnPhoneChanged(object? sender, TextChangedEventArgs e) =>
        Tell(PhoneField, TextMask.Phone, FormRules.Phone, e.NewTextValue?.Length > 14 ? "Celular certo" : "Telefone fixo certo",
            "Fixo ou celular, com ou sem +55");

    // Só fala quando a máscara está completa: no meio da digitação, ainda não há o que dizer.
    private static void Tell(VaultTextField field, TextMask mask, Func<string, string?> rule, string right, string hint)
    {
        var problem = mask.IsComplete(field.Text) ? rule(field.Text!) : null;
        field.Error = problem;
        field.State = mask.IsComplete(field.Text) && problem is null ? FieldState.Success : FieldState.Normal;
        field.Hint = field.State == FieldState.Success ? right : hint;
    }

    private void OnPasteExamples(object? sender, EventArgs e)
    {
        DocumentField.Text = "12abc34501de35";
        PhoneField.Text = "+55 11 98765-4321";
        PlateField.Text = "abc1d23";
    }
    // /snippet:form.styled.masks.code
}
