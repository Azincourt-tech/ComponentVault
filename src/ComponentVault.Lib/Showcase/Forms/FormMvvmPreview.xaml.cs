using ComponentVault.Lib.Controls;

namespace ComponentVault.Lib.Showcase.Forms;

[ShowcasePreview("form.mvvm")]
public partial class FormMvvmPreview : ContentView
{
    private readonly QuantityForm _quantity = new();

    public FormMvvmPreview()
    {
        InitializeComponent();
        RulePicker.ItemsSource = AnnotationSample.All.ToList();
        RulePicker.SelectedIndex = 0;
    }

    private void OnQuantityChanged(object? sender, TextChangedEventArgs e)
    {
        QuantityField.Error = _quantity.Try(e.NewTextValue);
        QuantityLabel.Text = $"{_quantity.Quantity}";
    }

    private void OnReview(object? sender, EventArgs e)
    {
        ((ReviewForm)Review.BindingContext).ReviewCommand.Execute(null);
        ErrorFor.ShowAll(Review);
    }

    private void OnRuleChanged(object? sender, EventArgs e)
    {
        if (RulePicker.SelectedItem is not AnnotationSample sample) return;
        RuleNote.Text = sample.Note;
        RuleField.Text = sample.Example;
        Judge(sample);
    }

    private void OnRuleTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (RulePicker.SelectedItem is AnnotationSample sample) Judge(sample);
    }

    private void Judge(AnnotationSample sample)
    {
        var accepted = sample.Accepts(RuleField.Text);
        RuleField.State = accepted ? FieldState.Success : FieldState.Error;
        RuleField.Hint = accepted ? "Passa" : "Não passa";
    }
}
