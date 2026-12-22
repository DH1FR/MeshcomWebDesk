using System.Collections;
using System.Reflection;

namespace MeshcomWebDesk.Tests.Settings;

/// <summary>
/// Fills every public property of a settings object with its own non-default value, and compares two such objects
/// property by property. Used to find settings that are lost on the way to disk or through a form.
/// </summary>
internal static class SettingsReflection
{
    /// <summary>Sets every writable property to a value that differs from the default (recursively, lists get two elements).</summary>
    public static T Populate<T>() where T : new()
    {
        var counter = 0;
        return (T)Populate(typeof(T), ref counter)!;
    }

    private static object? Populate(Type type, ref int n)
    {
        var obj = Activator.CreateInstance(type)!;
        foreach (var p in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!p.CanRead || !p.CanWrite || p.GetIndexParameters().Length > 0) continue;
            var current = p.GetValue(obj);
            p.SetValue(obj, Value(p.PropertyType, current, p.Name, ref n));
        }
        return obj;
    }

    private static object? Value(Type t, object? current, string name, ref int n)
    {
        n++;
        var u = Nullable.GetUnderlyingType(t) ?? t;

        if (u == typeof(string))   return $"{name}-{n}";
        if (u == typeof(bool))     return current is bool b ? !b : true;
        if (u == typeof(int))      return 100 + n;
        if (u == typeof(long))     return 100L + n;
        if (u == typeof(double))   return 100 + n + 0.5;
        if (u == typeof(Guid))     return new Guid(n, 0, 0, [1, 2, 3, 4, 5, 6, 7, 8]);
        if (u == typeof(TimeSpan)) return TimeSpan.FromMinutes(n);
        if (u.IsEnum)
        {
            var values = Enum.GetValues(u).Cast<object>().ToList();
            var i = current is null ? 0 : values.IndexOf(current);
            return values[(i + 1) % values.Count];
        }
        if (u.IsGenericType && u.GetGenericTypeDefinition() == typeof(List<>))
        {
            var item = u.GetGenericArguments()[0];
            var list = (IList)Activator.CreateInstance(u)!;
            for (var k = 0; k < 2; k++) list.Add(Value(item, null, name, ref n));
            return list;
        }
        if (u.IsGenericType && u.GetGenericTypeDefinition() == typeof(Dictionary<,>) &&
            u.GetGenericArguments() is [var kt, var vt] && kt == typeof(string))
        {
            var dict = (IDictionary)Activator.CreateInstance(u)!;
            dict[$"{name}Key-{n}"] = Value(vt, null, name, ref n);
            return dict;
        }
        if (u.IsClass && u.GetConstructor(Type.EmptyTypes) is not null)
            return Populate(u, ref n);

        throw new NotSupportedException($"Settings property {name} has type {t} – teach SettingsReflection how to fill it.");
    }

    /// <summary>Paths (e.g. "Qrz.Password", "Nodes[1].Name") of every value that differs between the two objects.</summary>
    public static List<string> Differences(object? expected, object? actual, string path = "")
    {
        var diffs = new List<string>();
        Compare(expected, actual, path, diffs);
        return diffs;
    }

    /// <summary>Drops the differences below the given property paths (list indices are ignored: "CalendarBeacons.Foo" matches "CalendarBeacons[1].Foo").</summary>
    public static List<string> Without(IEnumerable<string> diffs, params string[] ignoredPaths) =>
        diffs.Where(d =>
        {
            var path = System.Text.RegularExpressions.Regex.Replace(d, @"\[\d+\]", "");
            return !ignoredPaths.Any(x => path.StartsWith(x, StringComparison.Ordinal));
        }).ToList();

    private static void Compare(object? e, object? a, string path, List<string> diffs)
    {
        if (e is null || a is null)
        {
            if (!ReferenceEquals(e, a)) diffs.Add($"{path} (expected {Show(e)}, got {Show(a)})");
            return;
        }

        var t = e.GetType();
        if (t == typeof(string) || t.IsPrimitive || t.IsEnum || t == typeof(Guid) || t == typeof(TimeSpan) || t == typeof(decimal))
        {
            if (!e.Equals(a)) diffs.Add($"{path} (expected {Show(e)}, got {Show(a)})");
            return;
        }

        if (e is IDictionary de && a is IDictionary da)
        {
            if (de.Count != da.Count) { diffs.Add($"{path} (expected {de.Count} entries, got {da.Count})"); return; }
            foreach (DictionaryEntry kv in de)
            {
                if (!da.Contains(kv.Key)) diffs.Add($"{path}[{kv.Key}] (missing)");
                else Compare(kv.Value, da[kv.Key], $"{path}[{kv.Key}]", diffs);
            }
            return;
        }

        if (e is IEnumerable le && a is IEnumerable la)
        {
            var el = le.Cast<object?>().ToList();
            var al = la.Cast<object?>().ToList();
            if (el.Count != al.Count) { diffs.Add($"{path} (expected {el.Count} items, got {al.Count})"); return; }
            for (var i = 0; i < el.Count; i++) Compare(el[i], al[i], $"{path}[{i}]", diffs);
            return;
        }

        foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!p.CanRead || p.GetIndexParameters().Length > 0) continue;
            Compare(p.GetValue(e), p.GetValue(a), string.IsNullOrEmpty(path) ? p.Name : $"{path}.{p.Name}", diffs);
        }
    }

    private static string Show(object? v) => v is null ? "null" : v is string s ? $"\"{s}\"" : v.ToString() ?? "?";
}
