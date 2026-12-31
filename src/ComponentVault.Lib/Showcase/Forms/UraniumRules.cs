using System.ComponentModel.DataAnnotations;
using System.Reflection;
using ComponentVault.Lib.Theming;
using InputKit.Shared.Controls;
using InputKit.Shared.Validations;
using Microsoft.Maui.Handlers;
using UraniumUI.Material.Controls;
using UraniumUI.Options;
using CheckBox = UraniumUI.Material.Controls.CheckBox;

namespace ComponentVault.Lib.Showcase.Forms;

// snippet:form.uranium.rules
/// <summary>Uma regra sua num campo da Uranium: a frase de erro pode mudar conforme o que está errado.</summary>
public sealed class RuleValidation : IValidation
{
    /// <summary>"Cpf", "Mobile" ou "Email", para escrever direto no XAML.</summary>
    public string Rule { get; set; } = "";

    public string Message { get; private set; } = "";

    public bool Validate(object value)
    {
        var text = value as string ?? "";
        Message = (text.Length == 0, Rule) switch
        {
            (true, _) => "", // campo vazio é com o RequiredValidation
            (_, "Cpf") => FormRules.Cpf(text),
            (_, "Mobile") => FormRules.Mobile(text),
            (_, "Email") => FormRules.Email(text),
            _ => null,
        } ?? "";
        return Message.Length == 0;
    }
}

/// <summary>
/// Faz o <c>AutoFormView</c> obedecer aos atributos do .NET. Sem isto, ele cria os campos e ignora o
/// <c>[Required]</c> e o <c>[Range]</c> da classe.
/// </summary>
public sealed class AnnotationValidation(ValidationAttribute rule, string name) : IValidation
{
    public string Message => rule.FormatErrorMessage(name);

    public bool Validate(object value) => rule.IsValid(value);

    public static IEnumerable<IValidation> For(PropertyInfo property) =>
        property.GetCustomAttributes<ValidationAttribute>()
            .Select(rule => new AnnotationValidation(rule, property.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? property.Name));
}

/// <summary>Uma vez, na abertura do app: <c>builder.Services.Configure&lt;AutoFormViewOptions&gt;(UraniumForms.Configure)</c>.</summary>
public static class UraniumForms
{
    public static void Configure(AutoFormViewOptions options)
    {
        options.ValidationFactory = AnnotationValidation.For;
        options.PostEditorActions.Add((editor, _) => Dress(editor));
    }

    /// <summary>
    /// Os campos da biblioteca desenham o título por fora do campo do sistema, e o leitor de tela dizia só "caixa de edição".
    /// Aqui o título vira o nome dele.
    /// </summary>
    public static void NameFields() => ViewHandler.ViewMapper.AppendToMapping("TitledField", (_, view) =>
    {
        if (view is not (InputView or UraniumUI.Controls.AutoCompleteView)) return;
        for (var (above, steps) = (((Element)view).Parent, 0); above is not null && steps < 5; (above, steps) = (above.Parent, steps + 1))
        {
            if (above is not InputField field) continue;
            Accessible.NameField((BindableObject)view, field.Title);
            return;
        }
    });

    // Os campos nascem com as cores do Material, que o app não tem. Aqui eles passam para as do design system.
    private static void Dress(View editor)
    {
        foreach (var view in editor.GetVisualTreeDescendants())
        {
            switch (view)
            {
                case TextField field:
                    field.SetThemeColor(TextField.TextColorProperty, "Ink");
                    field.SetDynamicResource(VisualElement.StyleProperty, "UraniumField");
                    break;
                case InputField field:
                    field.SetDynamicResource(VisualElement.StyleProperty, "UraniumField");
                    break;
                case SelectionView choice:
                    choice.SetThemeColor(SelectionView.ColorProperty, "Accent");
                    choice.SetThemeColor(SelectionView.BackgroundColorProperty, "FieldFill");
                    break;
                case CheckBox box:
                    box.SetThemeColor(CheckBox.ColorProperty, "Accent");
                    box.SetThemeColor(CheckBox.TextColorProperty, "Ink");
                    box.SetThemeColor(CheckBox.BorderColorProperty, "InkSecondary");
                    break;
            }
        }
    }
}
// /snippet:form.uranium.rules

// snippet:form.uranium.model
public enum CabinClass
{
    Econômica,
    Executiva,
}

/// <summary>O formulário inteiro sai desta classe: o tipo escolhe o campo, e os atributos dão o nome e a regra.</summary>
public class TripRequest
{
    [Display(Name = "Destino"), Required(ErrorMessage = "Informe o destino.")]
    public string Destination { get; set; } = "";

    [Display(Name = "Passageiros"), Range(1, 9, ErrorMessage = "De 1 a 9 passageiros.")]
    public int Travelers { get; set; } = 1;

    [Display(Name = "Data da ida")]
    public DateTime Departure { get; set; } = DateTime.Today.AddDays(7);

    [Display(Name = "Classe")]
    public CabinClass Cabin { get; set; }

    [Display(Name = "Bagagem despachada")]
    public bool Luggage { get; set; }
}
// /snippet:form.uranium.model
