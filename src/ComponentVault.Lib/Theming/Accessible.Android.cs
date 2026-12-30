#if ANDROID
using Android.OS;
using AndroidX.Core.View;
using AndroidX.Core.View.Accessibility;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using AView = Android.Views.View;
using NodeAction = AndroidX.Core.View.Accessibility.AccessibilityNodeInfoCompat.AccessibilityActionCompat;

namespace ComponentVault.Lib.Theming;

public static partial class Accessible
{
    private static partial void Attach(ViewHandler handler, VisualElement element)
    {
        if (handler.PlatformView is not AView view) return;
        // Só em quem tem algo a dizer: posto numa rolagem, ele tomava o lugar do que diz ao leitor que ela rola, e o TalkBack
        // passava a ler a página inteira como um texto só.
        if (Speaks(element) && ViewCompat.GetAccessibilityDelegate(view) is not SpokenDelegate)
            ViewCompat.SetAccessibilityDelegate(view, new SpokenDelegate(ViewCompat.GetAccessibilityDelegate(view), element) { Handler = handler });
        // Com papel, ajuste ou ações, o leitor para no elemento inteiro, e não em cada texto de dentro.
        if (AutomationProperties.GetIsInAccessibleTree(element) != false && (RoleOf(element) != TouchRole.None || RangeOf(element) is not null || ActionsOf(element).Count > 0))
        {
            view.ImportantForAccessibility = Android.Views.ImportantForAccessibility.Yes;
            ViewCompat.SetScreenReaderFocusable(view, true);
        }
        // Com o elemento em foco, a mudança é falada na hora.
        TidyContainer(handler, element);
        if (RangeOf(element)?.IsQuiet != true) ViewCompat.SetStateDescription(view, StateText(element));
        if ((element.GetValue(ReadAfterProperty) as VisualElement)?.Handler?.PlatformView is AView before)
        {
            if (before.Id == AView.NoId) before.Id = AView.GenerateViewId();
            view.AccessibilityTraversalAfter = before.Id;
        }
    }

    // O MAUI põe o toque, e com ele o foco, na view de fora, que não tem nome: o leitor de tela parava nela e dizia "sem
    // rótulo". Escondida, quem fala é a de dentro, a não ser que o elemento inteiro seja enfeite.
    private static partial void TidyContainer(ViewHandler handler, VisualElement element)
    {
        if (handler.ContainerView is not AView container) return;
        if (AutomationProperties.GetExcludedWithChildren(element) == true) container.ImportantForAccessibility = Android.Views.ImportantForAccessibility.NoHideDescendants;
        else if (AutomationProperties.GetIsInAccessibleTree(element) == false || IsUsed(element)) container.ImportantForAccessibility = Android.Views.ImportantForAccessibility.No;
    }

    private static partial void Reappear(IViewHandler handler, VisualElement element)
    {
        if (AutomationProperties.GetExcludedWithChildren(element) == true) return;
        foreach (var part in new[] { handler.PlatformView as AView, handler.ContainerView as AView })
        {
            if (part?.ImportantForAccessibility == Android.Views.ImportantForAccessibility.NoHideDescendants)
                part.ImportantForAccessibility = AutomationProperties.GetIsInAccessibleTree(element) == false
                    ? Android.Views.ImportantForAccessibility.No : Android.Views.ImportantForAccessibility.Auto;
        }
    }

    private static partial bool IsReaderOnCore() =>
        (Platform.AppContext.GetSystemService(Android.Content.Context.AccessibilityService) as Android.Views.Accessibility.AccessibilityManager)?.IsTouchExplorationEnabled == true;

    private static partial object? FocusIn(VisualElement area) =>
        IsReaderOn && area.Handler?.PlatformView is AView view ? First(view, v => v.IsAccessibilityFocused) : null;

    private static partial void Enter(VisualElement layer)
    {
        if (layer.Handler?.PlatformView is not Android.Views.ViewGroup group) return;
        for (var i = 0; i < group.ChildCount; i++)
        {
            if (First(group.GetChildAt(i), IsSpoken) is not { } first) continue;
            Focus(first);
            return;
        }
    }

    private static partial bool Return(object origin) => origin is AView view && view.Handle != IntPtr.Zero && Focus(view);

    private static partial bool Focus(VisualElement view) => view.Handler?.PlatformView is AView native && Focus(native);

    private static bool Focus(AView view) =>
        view is { IsAttachedToWindow: true, IsShown: true } && view.PerformAccessibilityAction(Android.Views.Accessibility.Action.AccessibilityFocus, null);

    private static bool IsSpoken(AView view) =>
        view.IsShown && view.ImportantForAccessibility != Android.Views.ImportantForAccessibility.No
        && (!string.IsNullOrEmpty(view.ContentDescription) || view is Android.Widget.TextView { Text.Length: > 0 });

    private static AView? First(AView? view, Func<AView, bool> fits)
    {
        if (view is null || view.ImportantForAccessibility == Android.Views.ImportantForAccessibility.NoHideDescendants) return null;
        if (fits(view)) return view;
        for (var i = 0; view is Android.Views.ViewGroup group && i < group.ChildCount; i++)
        {
            if (First(group.GetChildAt(i), fits) is { } found) return found;
        }
        return null;
    }

    private static partial void Silence(ILabelHandler handler)
    {
        if (handler.PlatformView is AView view) view.ImportantForAccessibility = Android.Views.ImportantForAccessibility.No;
    }

    /// <summary>
    /// Com o TalkBack, o dedo que passa pela tela vira um aviso de "por cima", e é por ele que o leitor acha o elemento. O
    /// GraphicsView do MAUI fica com esse aviso e não o repassa: nenhum controle desenhado era encontrado pelo dedo.
    /// </summary>
    private sealed class HeardGraphicsView(Android.Content.Context context, Func<bool> isPassedThrough) : PlatformTouchGraphicsView(context)
    {
        public override bool OnHoverEvent(Android.Views.MotionEvent? e)
        {
            if (isPassedThrough()) return false; // só desenho: o que está atrás é que interessa
            if (e?.ActionMasked == Android.Views.MotionEventActions.HoverEnter) SendAccessibilityEvent(Android.Views.Accessibility.EventTypes.ViewHoverEnter);
            else if (e?.ActionMasked == Android.Views.MotionEventActions.HoverExit) SendAccessibilityEvent(Android.Views.Accessibility.EventTypes.ViewHoverExit);
            return base.OnHoverEvent(e);
        }
    }

    private static partial void RegisterPlatform() => GraphicsViewHandler.PlatformViewFactory = handler =>
        new HeardGraphicsView(handler.Context, () => (handler as IViewHandler)?.VirtualView is View { InputTransparent: true });

    /// <summary>
    /// Fica por cima do que o MAUI já põe em cada view. Herda do dele porque o MAUI só respeita um que seja desse tipo: outro
    /// qualquer ele trocaria pelo próprio quando o nome mudasse.
    /// </summary>
    private sealed class SpokenDelegate(AccessibilityDelegateCompat? original, VisualElement element) : MauiAccessibilityDelegateCompat(original)
    {
        private const int FirstAction = 0x02000000; // ações nossas precisam de um número fora da faixa das do sistema

        public override void OnInitializeAccessibilityNodeInfo(AView? host, AccessibilityNodeInfoCompat? info)
        {
            base.OnInitializeAccessibilityNodeInfo(host, info);
            if (info is null) return;

            var role = RoleOf(element);
            info.ClassName = role switch
            {
                TouchRole.Button => "android.widget.Button",
                TouchRole.Choice => "android.widget.RadioButton",
                TouchRole.Check => "android.widget.CheckBox",
                TouchRole.Toggle => "android.widget.Switch",
                TouchRole.Slider => "android.widget.SeekBar",
                TouchRole.Image => "android.widget.ImageView",
                _ => info.ClassName,
            };
            // Estes dois o Android não tem: a palavra é nossa.
            if (role is TouchRole.Tab) info.RoleDescription = "aba";
            else if (role is TouchRole.Link) info.RoleDescription = "link";
            info.StateDescription = StateText(element);

            if (element.IsEnabled && IsTapped(element))
            {
                info.Clickable = true;
                info.AddAction(NodeAction.ActionClick);
            }
            if (!element.IsEnabled) info.Enabled = false;

            if (GetIsOpen(element) is { } open) info.AddAction(open ? NodeAction.ActionCollapse : NodeAction.ActionExpand);

            if (RangeOf(element) is { } range)
            {
                info.RangeInfo = AccessibilityNodeInfoCompat.RangeInfoCompat.Obtain(
                    AccessibilityNodeInfoCompat.RangeInfoCompat.RangeTypeFloat, (float)range.Min, (float)range.Max, (float)range.Value);
                if (range.Value < range.Max) info.AddAction(NodeAction.ActionScrollForward);
                if (range.Value > range.Min) info.AddAction(NodeAction.ActionScrollBackward);
            }

            var actions = ActionsOf(element);
            for (var i = 0; i < actions.Count; i++) info.AddAction(new NodeAction(FirstAction + i, new Java.Lang.String(actions[i].Name)));
        }

        public override bool PerformAccessibilityAction(AView? host, int action, Bundle? args)
        {
            var actions = ActionsOf(element);
            if (action >= FirstAction && action < FirstAction + actions.Count)
            {
                actions[action - FirstAction].Run();
                return true;
            }
            if (RangeOf(element) is { } range)
            {
                if (action == NodeAction.ActionScrollForward?.Id) { range.Step(+1); return true; }
                if (action == NodeAction.ActionScrollBackward?.Id) { range.Step(-1); return true; }
            }
            var opens = action == NodeAction.ActionExpand?.Id || action == NodeAction.ActionCollapse?.Id;
            if (action == NodeAction.ActionClick?.Id || opens)
            {
                if (!element.IsEnabled) return false;
                if (!Tap(element)) return base.PerformAccessibilityAction(host, action, args);
                host?.SendAccessibilityEvent(Android.Views.Accessibility.EventTypes.ViewClicked);
                return true;
            }
            return base.PerformAccessibilityAction(host, action, args);
        }
    }
}
#endif
