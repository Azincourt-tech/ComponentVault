#if DEBUG || MEMORY_PROBE
using System.Reflection;

namespace ComponentVault.App;

/// <summary>
/// Diz quem segura um objeto: percorre o que se alcança a partir dos campos estáticos e do aplicativo, até chegar nele.
/// Sem caminho nenhum, quem o segura está do lado do Android. Leva alguns segundos e para a tela: só para o <see cref="LeakHunt"/>.
/// </summary>
internal static class LeakPath
{
    private const BindingFlags Own = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic;
    private static readonly string[] s_suspects = ["ComponentVault", "Mono.Android", "Microsoft.Maui", "Syncfusion", "UraniumUI", "CommunityToolkit", "Maui.Tabs", "MauiIcons", "Plugin", "LiveCharts", "Microcharts"];
    private static readonly Dictionary<Type, FieldInfo[]> s_fields = [];

    public static string Find(object target)
    {
        var from = new Dictionary<object, (object? Parent, string Name)>(ReferenceEqualityComparer.Instance);
        var queue = new Queue<object>();

        void Reach(object? value, object? parent, string name)
        {
            if (value is null or string or Type or MemberInfo or Assembly or System.Reflection.Module || value.GetType().IsPrimitive || value.GetType().IsEnum) return;
            if (ReferenceEquals(value, from) || value.GetType().Name is "WeakReference" or "WeakReference`1" or "ConditionalWeakTable`2" or "DependentHandle") return; // não seguram
            if (from.TryAdd(value, (parent, name))) queue.Enqueue(value);
        }

        Reach(Microsoft.Maui.Controls.Application.Current, null, "Application.Current");
        // Só quem conhece as telas: ler os campos internos do .NET derruba o app.
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies().Where(a => s_suspects.Any(name => a.GetName().Name!.StartsWith(name, StringComparison.Ordinal))))
        {
            Type?[] types;
            try { types = assembly.GetTypes(); }
            catch (ReflectionTypeLoadException e) { types = e.Types; }
            foreach (var type in types)
            {
                if (type is null || type.ContainsGenericParameters || type == typeof(LeakPath)) continue;
                foreach (var field in type.GetFields(Own | BindingFlags.Static))
                {
                    if (field.IsLiteral || !IsWorth(field.FieldType)) continue;
                    try { Reach(field.GetValue(null), null, $"{type.Name}.{field.Name}"); }
                    catch (Exception) { /* tipo que não se inicia neste aparelho */ }
                }
            }
        }

        while (queue.TryDequeue(out var current))
        {
            if (ReferenceEquals(current, target)) return Describe(target, from);
            if (current is Array array)
            {
                if (array.GetType().GetElementType() is { IsPrimitive: false }) foreach (var item in array) Reach(item, current, "[]");
                continue;
            }
            foreach (var field in FieldsOf(current.GetType()))
            {
                try { Reach(field.GetValue(current), current, field.Name); }
                catch (Exception) { /* campo que não se lê por reflexão */ }
            }
        }
        return $"sem caminho pelo .NET ({from.Count} objetos): quem segura está no Android";
    }

    private static string Describe(object target, Dictionary<object, (object? Parent, string Name)> from)
    {
        var steps = new List<string>();
        for (object? step = target; step is not null; step = from[step].Parent) steps.Add($"{from[step].Name}:{step.GetType().Name}");
        steps.Reverse();
        return string.Join(" > ", steps);
    }

    private static bool IsWorth(Type type) =>
        type is { IsPrimitive: false, IsPointer: false, IsFunctionPointer: false, IsByRefLike: false, IsEnum: false } && type != typeof(string);

    private static FieldInfo[] FieldsOf(Type type)
    {
        if (s_fields.TryGetValue(type, out var known)) return known;
        var fields = new List<FieldInfo>();
        for (var t = type; t is not null && t != typeof(object); t = t.BaseType)
            fields.AddRange(t.GetFields(Own | BindingFlags.Instance).Where(f => IsWorth(f.FieldType)));
        return s_fields[type] = [.. fields];
    }
}
#endif
