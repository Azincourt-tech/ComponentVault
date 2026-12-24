using System.Globalization;
using Syncfusion.Maui.Toolkit.NumericEntry;

namespace ComponentVault.Lib.Showcase.Forms;

[ShowcasePreview("form.syncfusion")]
public partial class FormSyncfusionPreview : ContentView
{
    // snippet:form.syncfusion.code
    private static readonly CultureInfo Brazil = CultureInfo.GetCultureInfo("pt-BR");

    public FormSyncfusionPreview()
    {
        InitializeComponent();
        BudgetEntry.Culture = PeopleEntry.Culture = Brazil; // sem isto, a moeda sai na língua do aparelho
        ShowNumbers();
    }

    private void OnCpfCompleted(object? sender, EventArgs e) => MobileEntry.Focus();

    private void OnNumbersChanged(object? sender, NumericEntryValueChangedEventArgs e) => ShowNumbers();

    private void ShowNumbers()
    {
        if (NumbersNote is null || BudgetEntry?.Value is not { } budget || PeopleEntry?.Value is not { } people || people < 1) return;
        NumbersNote.Text = $"{(budget / people).ToString("C", Brazil)} para cada pessoa.";
    }
    // /snippet:form.syncfusion.code
}
