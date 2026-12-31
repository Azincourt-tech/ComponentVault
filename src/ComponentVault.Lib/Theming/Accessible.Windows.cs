#if WINDOWS
using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.System;

namespace ComponentVault.Lib.Theming;

public static partial class Accessible
{
    private static readonly DependencyProperty s_owner = DependencyProperty.RegisterAttached("AccessibleOwner", typeof(object), typeof(Accessible), null);
    private static readonly DependencyProperty s_layer = DependencyProperty.RegisterAttached("AccessibleLayer", typeof(object), typeof(Accessible), null);
    private static readonly DependencyProperty s_row = DependencyProperty.RegisterAttached("AccessibleRow", typeof(object), typeof(Accessible), null);

    private static partial void Attach(ViewHandler handler, VisualElement element)
    {
        if (handler.PlatformView is not FrameworkElement view) return;
        if (GetIsFirst(element)) Microsoft.UI.Xaml.Controls.Canvas.SetZIndex(view, 1);
        if (GetIsGroup(element))
        {
            view.TabFocusNavigation = KeyboardNavigationMode.Once;
            view.XYFocusKeyboardNavigation = XYFocusKeyboardNavigationMode.Enabled;
        }
        if (GetIsLayer(element) && view.GetValue(s_layer) is null)
        {
            view.SetValue(s_layer, new object());
            view.TabFocusNavigation = KeyboardNavigationMode.Cycle; // o Tab dá a volta na camada, sem sair por trás dela
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetIsDialog(view, true);
            view.KeyDown += (_, e) =>
            {
                if (e.Handled || e.Key != VirtualKey.Escape || element.GetValue(CloseProperty) is not Action close) return;
                e.Handled = true;
                close();
            };
        }
        if (RoleOf(element) == TouchRole.None && RangeOf(element) is null && ActionsOf(element).Count == 0) return;
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetAutomationControlType(view, RoleOf(element) switch
        {
            TouchRole.Button => AutomationControlType.Button,
            TouchRole.Link => AutomationControlType.Hyperlink,
            TouchRole.Tab => AutomationControlType.TabItem,
            TouchRole.Choice => AutomationControlType.RadioButton,
            TouchRole.Check => AutomationControlType.CheckBox,
            TouchRole.Toggle => AutomationControlType.Button,
            TouchRole.Slider => AutomationControlType.Slider,
            TouchRole.Image => AutomationControlType.Image,
            _ => AutomationControlType.Custom,
        });
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetItemStatus(view, StateText(element) ?? string.Empty);

        // O que arrasta e responde às setas também entra, mesmo sem papel.
        var acts = RangeOf(element) is not null || RoleOf(element) != TouchRole.None && IsTapped(element);
        view.IsTabStop = acts && element.IsEnabled && view.GetValue(s_row) is null;
        view.UseSystemFocusVisuals = acts;
        if (!acts || view.GetValue(s_owner) is not null) return;
        view.SetValue(s_owner, new object());
        PointerCue.Attach(view, element, glows: true);
        view.KeyDown += (_, e) => e.Handled = !e.Handled && ReferenceEquals(e.OriginalSource, view) && Press(element, e.Key);
        element.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(VisualElement.IsEnabled)) view.IsTabStop = element.IsEnabled && view.GetValue(s_row) is null;
            else if (e.PropertyName == SemanticProperties.DescriptionProperty.PropertyName && view.GetValue(s_row) is SelectorItem item) Name(item, element);
        };
        view.Loaded += (_, _) => GiveToList(view, element);
        if (view.IsLoaded) GiveToList(view, element);
    }

    // Numa CollectionView, quem recebe o foco e anda com as setas é a moldura nativa da linha, que não sabia tocar: o Enter
    // não fazia nada, e o Tab parava duas vezes na mesma linha. Ela passa a responder pela linha, com o nome dela.
    private static void GiveToList(FrameworkElement view, VisualElement element)
    {
        if (element.Parent is not ItemsView && element.Parent?.Parent is not ItemsView) return;
        DependencyObject? above = view;
        while (above is not (null or SelectorItem)) above = VisualTreeHelper.GetParent(above);
        if (above is not SelectorItem item) return;

        view.SetValue(s_row, item);
        view.IsTabStop = false;
        Name(item, element);
        var isNew = item.GetValue(s_row) is null;
        item.SetValue(s_row, new WeakReference<VisualElement>(element));
        if (!isNew) return;
        item.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler((_, e) =>
        {
            if (!ReferenceEquals(e.OriginalSource, item) || item.GetValue(s_row) is not WeakReference<VisualElement> kept || !kept.TryGetTarget(out var row)) return;
            // As setas continuam com a lista.
            if (e.Key is VirtualKey.Enter or VirtualKey.Space) e.Handled = Press(row, e.Key);
        }), handledEventsToo: true);
    }

    private static void Name(SelectorItem item, VisualElement element) =>
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(item, SemanticProperties.GetDescription(element) ?? string.Empty);

    private static partial void TidyContainer(ViewHandler handler, VisualElement element) { }

    // O MAUI só liga o teclado ao toque no Android. Aqui, o Enter e o espaço tocam, e as setas ajustam.
    private static bool Press(VisualElement element, VirtualKey key)
    {
        if (!element.IsEnabled) return false;
        if (RangeOf(element) is { } range && key is VirtualKey.Left or VirtualKey.Down or VirtualKey.Right or VirtualKey.Up)
        {
            range.Step(key is VirtualKey.Right or VirtualKey.Up ? +1 : -1);
            return true;
        }
        return key is VirtualKey.Enter or VirtualKey.Space && Tap(element);
    }

    private static partial void RegisterPlatform() { }

    private static partial void Reappear(IViewHandler handler, VisualElement element) { }

    private static partial bool IsReaderOnCore() => false; // o Narrador anda pelo teclado, e não por toque

    private static partial object? FocusIn(VisualElement area)
    {
        if (area.Handler?.PlatformView is not FrameworkElement { XamlRoot: { } root } view || FocusManager.GetFocusedElement(root) is not UIElement focused) return null;
        for (DependencyObject? above = focused; above is not null; above = VisualTreeHelper.GetParent(above))
        {
            if (ReferenceEquals(above, view)) return focused;
        }
        return null;
    }

    private static partial void Enter(VisualElement layer)
    {
        if (layer.Handler?.PlatformView is FrameworkElement view && FocusManager.FindFirstFocusableElement(view) is UIElement first) first.Focus(FocusState.Programmatic);
    }

    private static partial bool Return(object origin) => (origin as UIElement)?.Focus(FocusState.Programmatic) == true;

    private static partial bool Focus(VisualElement view) => (view.Handler?.PlatformView as UIElement)?.Focus(FocusState.Programmatic) == true;

    private static partial void Silence(ILabelHandler handler)
    {
        if (handler.PlatformView is { } view) Microsoft.UI.Xaml.Automation.AutomationProperties.SetAccessibilityView(view, AccessibilityView.Raw);
    }
}
#endif
