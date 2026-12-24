using ComponentVault.Lib.Controls;
using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Forms;

[ShowcasePreview("form.base")]
public partial class FormBasePreview : ContentView
{
    // snippet:form.base.code
    public FormBasePreview()
    {
        InitializeComponent();
        PlanPicker.ItemsSource = new[] { "Mensal", "Anual", "Para a equipe" };
    }

    // A tecla "Próximo" só avisa que foi tocada: quem leva o foco é o código.
    private void OnNext(object? sender, EventArgs e)
    {
        Entry[] order = [NameEntry, CpfEntry, EmailEntry, MobileEntry];
        order[Array.IndexOf(order, (Entry)sender!) + 1].Focus();
    }

    private void OnSend(object? sender, EventArgs e)
    {
        // Confere todos, e não para no primeiro: a pessoa vê de uma vez tudo o que falta.
        View?[] wrong =
        [
            Check(NameEntry, NameError, Need(NameEntry.Text, "Informe seu nome.", FormRules.FullName)),
            Check(CpfEntry, CpfError, Need(CpfEntry.Text, "Informe o CPF.", FormRules.Cpf)),
            Check(EmailEntry, EmailError, Need(EmailEntry.Text, "Informe o e-mail.", FormRules.Email)),
            Check(MobileEntry, MobileError, Need(MobileEntry.Text, "Informe o celular.", FormRules.Mobile)),
            Check(PlanPicker, PlanError, PlanPicker.SelectedIndex < 0 ? "Escolha um plano." : null),
            Check(TermsBox, TermsError, TermsBox.IsChecked ? null : "É preciso aceitar os termos."),
        ];
        var first = wrong.FirstOrDefault(view => view is not null);
        if (first is Entry entry) entry.Focus();

        StatusLabel.IsVisible = true;
        var count = wrong.Count(view => view is not null);
        StatusLabel.Text = count == 0 ? "Enviado." : count == 1 ? "Corrija 1 campo." : $"Corrija {count} campos.";
    }

    private static string? Need(string? text, string empty, Func<string, string?> rule) =>
        string.IsNullOrWhiteSpace(text) ? empty : rule(text);

    private static View? Check(View field, Label error, string? problem)
    {
        (error.Text, error.IsVisible) = (problem, problem is not null);
        return problem is null ? null : field;
    }

    private void OnNativeCheck(object? sender, EventArgs e)
    {
        var problem = Need(NativeEntry.Text, "Informe o CEP.", FormRules.Cep);
#if ANDROID
        // O balão abre no campo com foco.
        if (NativeEntry.Handler?.PlatformView is Android.Widget.EditText field)
        {
            NativeEntry.Focus();
            field.Error = problem;
        }
#elif WINDOWS
        if (NativeEntry.Handler?.PlatformView is Microsoft.UI.Xaml.Controls.TextBox field) field.Description = problem;
#endif
    }
    // /snippet:form.base.code
}
