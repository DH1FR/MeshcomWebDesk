using System.Text.Json;
using MeshcomWebDesk.Models;

namespace MeshcomWebDesk.Helpers;

/// <summary>
/// The configuration system merges lists from several files entry by entry: a saved list that is shorter than the
/// one in appsettings.json got the remaining default entries back (removed groups and bot commands reappeared).
/// For every list that the user's appsettings.override.json contains, only that file counts.
/// </summary>
public static class SettingsListOverride
{
    public static void Apply(MeshcomSettings settings, string overrideFile)
    {
        if (!File.Exists(overrideFile)) return;

        var lists = typeof(MeshcomSettings).GetProperties()
            .Where(p => p.CanWrite && p.PropertyType.IsGenericType &&
                        p.PropertyType.GetGenericTypeDefinition() == typeof(List<>))
            .ToList();

        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(overrideFile), new JsonDocumentOptions
            {
                CommentHandling     = JsonCommentHandling.Skip,
                AllowTrailingCommas = true
            });
            if (!doc.RootElement.TryGetProperty(MeshcomSettings.SectionName, out var section)) return;

            // The override file alone, bound onto empty lists (the binder appends to existing entries).
            var own = new MeshcomSettings();
            foreach (var p in lists) p.SetValue(own, Activator.CreateInstance(p.PropertyType));
            new ConfigurationBuilder()
                .AddJsonFile(Path.GetFullPath(overrideFile), optional: true, reloadOnChange: false)
                .Build()
                .GetSection(MeshcomSettings.SectionName)
                .Bind(own);

            foreach (var p in lists)
                if (section.TryGetProperty(p.Name, out var value) && value.ValueKind == JsonValueKind.Array)
                    p.SetValue(settings, p.GetValue(own));
        }
        catch (Exception ex) when (ex is JsonException or IOException or InvalidDataException)
        {
            // Unreadable or half-written file: keep what the configuration system delivered.
        }
    }
}
