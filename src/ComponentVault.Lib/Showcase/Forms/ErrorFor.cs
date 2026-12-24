using System.ComponentModel;
using ComponentVault.Lib.Controls;
using ComponentVault.Lib.Theming;
using Syncfusion.Maui.Toolkit.TextInputLayout;
using ValidationResult = System.ComponentModel.DataAnnotations.ValidationResult;

namespace ComponentVault.Lib.Showcase.Forms;

// snippet:form.errorfor
/// <summary>Quando o erro de um campo aparece.</summary>
public enum ErrorTiming
{
    /// <summary>Ao sair do campo. Depois de corrigido, some na hora, sem esperar sair de novo.</summary>
    OnLeave,

    /// <summary>A cada tecla. Bom para um código curto; num e-mail, reclama antes da hora.</summary>
    OnTyping,

    /// <summary>Só ao enviar.</summary>
    OnSubmit,
}

/// <summary>
/// A ponte entre o <c>ObservableValidator</c> e a tela: <c>forms:ErrorFor.Property="Cpf"</c> mostra o erro
/// daquela propriedade. A ViewModel valida sempre; aqui se decide <b>quando</b> a pessoa vê. Serve no
/// campo do design system, num <c>Label</c> (para caixas de seleção) e no <c>SfTextInputLayout</c>.
/// </summary>
public static class ErrorFor
{
    public static readonly BindableProperty PropertyProperty = BindableProperty.CreateAttached(
        "Property", typeof(string), typeof(ErrorFor), null, propertyChanged: (view, _, name) =>
        {
            if (view is VisualElement element && name is string { Length: > 0 } property) element.SetValue(LinkProperty, new Link(element, property));
        });

    public static readonly BindableProperty TimingProperty = BindableProperty.CreateAttached(
        "Timing", typeof(ErrorTiming), typeof(ErrorFor), ErrorTiming.OnLeave);

    private static readonly BindableProperty LinkProperty = BindableProperty.CreateAttached(
        "Link", typeof(object), typeof(ErrorFor), null);

    public static string? GetProperty(BindableObject view) => (string?)view.GetValue(PropertyProperty);

    public static void SetProperty(BindableObject view, string? value) => view.SetValue(PropertyProperty, value);

    public static ErrorTiming GetTiming(BindableObject view) => (ErrorTiming)view.GetValue(TimingProperty);

    public static void SetTiming(BindableObject view, ErrorTiming value) => view.SetValue(TimingProperty, value);

    /// <summary>Ao enviar: mostra todos os erros de uma vez e devolve o primeiro, na ordem da tela.</summary>
    public static VisualElement? ShowAll(VisualElement form)
    {
        VisualElement? first = null;
        foreach (var link in Links(form)) if (link.Show()) first ??= link.View;
        return first;
    }

    /// <summary>Formulário limpo: os erros voltam a esperar a pessoa mexer.</summary>
    public static void Reset(VisualElement form)
    {
        foreach (var link in Links(form)) link.Hide();
    }

    /// <summary>Leva a pessoa até o campo, com o teclado aberto quando é de digitar.</summary>
    public static async Task GoToAsync(VisualElement view)
    {
        await Reveal.ShowAsync(view);
        if (view is IFormField field) field.FocusInput();
        else view.SetSemanticFocus();
    }

    private static IEnumerable<Link> Links(VisualElement form) =>
        form.GetVisualTreeDescendants().OfType<BindableObject>().Select(view => view.GetValue(LinkProperty)).OfType<Link>();

    private sealed class Link
    {
        private readonly string _property;
        private INotifyDataErrorInfo? _source;
        private bool _touched; // a pessoa já mexeu no valor
        private bool _shown; // o erro já pode aparecer

        public Link(VisualElement view, string property)
        {
            (View, _property) = (view, property);
            view.BindingContextChanged += (_, _) => Connect();
            if (view is IFormField field) field.InputFocusChanged += (_, focus) => OnFocusChanged(focus.IsFocused);
            else if (view is SfTextInputLayout) view.Loaded += WatchContent;
            Connect();
        }

        public VisualElement View { get; }

        // No SfTextInputLayout, a caixa de texto é o conteúdo, que o XAML só põe depois.
        private void WatchContent(object? sender, EventArgs e)
        {
            View.Loaded -= WatchContent;
            if (View is SfTextInputLayout { Content: InputView input }) input.Unfocused += (_, _) => OnFocusChanged(false);
        }

        public bool Show()
        {
            _shown = true;
            Update();
            return Error is not null;
        }

        public void Hide()
        {
            _shown = _touched = false;
            Update();
        }

        private string? Error => _source?.GetErrors(_property).OfType<ValidationResult>().FirstOrDefault()?.ErrorMessage;

        private void Connect()
        {
            if (ReferenceEquals(_source, View.BindingContext)) return;
            if (_source is not null) _source.ErrorsChanged -= OnErrorsChanged;
            if (_source is INotifyPropertyChanged before) before.PropertyChanged -= OnValueChanged;
            _source = View.BindingContext as INotifyDataErrorInfo;
            if (_source is not null) _source.ErrorsChanged += OnErrorsChanged;
            if (_source is INotifyPropertyChanged after) after.PropertyChanged += OnValueChanged;
            Update();
        }

        private void OnValueChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != _property) return;
            _touched = true;
            // Sem foco para esperar (uma caixa de seleção), o valor mudar já é a pessoa ter terminado.
            var waits = View is IFormField or SfTextInputLayout;
            if (GetTiming(View) == ErrorTiming.OnTyping || (GetTiming(View) == ErrorTiming.OnLeave && !waits)) _shown = true;
            Update();
        }

        private void OnFocusChanged(bool focused)
        {
            // Passar por um campo vazio não é erro: ele só é cobrado no envio.
            if (!focused && _touched && GetTiming(View) == ErrorTiming.OnLeave) _shown = true;
            Update();
        }

        private void OnErrorsChanged(object? sender, DataErrorsChangedEventArgs e)
        {
            if (e.PropertyName == _property) Update();
        }

        private void Update()
        {
            var error = Error;
            // Corrigido: o próximo erro volta a esperar a pessoa sair do campo.
            if (error is null && GetTiming(View) == ErrorTiming.OnLeave) _shown = false;
            var visible = _shown ? error : null;

            switch (View)
            {
                case IFormField field:
                    field.Error = visible;
                    field.IsApproved = _touched && error is null && !field.IsInputFocused;
                    break;
                case SfTextInputLayout layout:
                    layout.ErrorText = visible ?? "";
                    layout.HasError = visible is not null;
                    break;
                case Label label:
                    label.Text = visible;
                    label.IsVisible = visible is not null;
                    break;
            }
        }
    }
}
// /snippet:form.errorfor
