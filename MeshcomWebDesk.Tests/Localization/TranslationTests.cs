using System.Text.Json;
using System.Text.RegularExpressions;

namespace MeshcomWebDesk.Tests.Localization;

/// <summary>
/// Every <c>Loc.T("de", "en")</c> / <c>Loc.TF(...)</c> text in the code must have a translation in each
/// built-in language file (es, fr, it) – they are keyed on the English text. Only literal pairs are found;
/// texts that are built at run time are not covered.
/// </summary>
public partial class TranslationTests
{
    private static readonly string[] Languages = ["es", "fr", "it"];

    // T("de", "en") or TF("de", "en", …) with an optional receiver (Loc., _loc., …). Only regular string literals.
    [GeneratedRegex(@"(?<![A-Za-z0-9_])(?:[A-Za-z_]+\.)?TF?\(\s*""((?:[^""\\\r\n]|\\.)*)""\s*,\s*""((?:[^""\\\r\n]|\\.)*)""")]
    private static partial Regex TextPair();

    [GeneratedRegex(@"\{\d+\}")]
    private static partial Regex Placeholder();

    private static readonly Lazy<string> ProjectDir = new(() =>
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "MeshcomWebDesk.sln")))
            dir = dir.Parent;
        return Path.Combine(dir?.FullName ?? throw new InvalidOperationException("MeshcomWebDesk.sln not found above " + AppContext.BaseDirectory), "MeshcomWebDesk");
    });

    /// <summary>English text → first place it is used.</summary>
    private static readonly Lazy<Dictionary<string, string>> UsedTexts = new(() =>
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        var files = Directory.EnumerateFiles(ProjectDir.Value, "*.*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".razor", StringComparison.Ordinal) || f.EndsWith(".cs", StringComparison.Ordinal))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                     && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"));

        foreach (var file in files)
        {
            var text = File.ReadAllText(file);
            foreach (Match m in TextPair().Matches(text))
            {
                var en = Unescape(m.Groups[2].Value);
                result.TryAdd(en, Path.GetRelativePath(ProjectDir.Value, file));
            }
        }
        return result;
    });

    private static Dictionary<string, string> LoadStrings(string lang)
    {
        var path = Path.Combine(ProjectDir.Value, "Languages", lang + ".json");
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var p in doc.RootElement.GetProperty("strings").EnumerateObject())
            result[p.Name] = p.Value.GetString() ?? string.Empty;   // like LanguageService: the last one wins
        return result;
    }

    private static List<string> DuplicateKeys(string lang)
    {
        var path = Path.Combine(ProjectDir.Value, "Languages", lang + ".json");
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        return doc.RootElement.GetProperty("strings").EnumerateObject()
            .GroupBy(p => p.Name, StringComparer.Ordinal).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
    }

    private static string Unescape(string s)
    {
        if (!s.Contains('\\')) return s;
        var sb = new System.Text.StringBuilder(s.Length);
        for (var i = 0; i < s.Length; i++)
        {
            if (s[i] != '\\' || i + 1 >= s.Length) { sb.Append(s[i]); continue; }
            var c = s[++i];
            switch (c)
            {
                case 'n':  sb.Append('\n'); break;
                case 'r':  sb.Append('\r'); break;
                case 't':  sb.Append('\t'); break;
                case 'u' when i + 4 < s.Length:
                    sb.Append((char)Convert.ToInt32(s.Substring(i + 1, 4), 16)); i += 4; break;
                default:   sb.Append(c); break;   // \" \\ \'
            }
        }
        return sb.ToString();
    }

    [Fact]
    public void The_scan_finds_the_texts_of_the_code()
    {
        // guards the scan itself: if the pattern stops matching, the other tests would pass for nothing
        Assert.True(UsedTexts.Value.Count > 1000, $"only {UsedTexts.Value.Count} texts found");
    }

    [Theory]
    [InlineData("es")]
    [InlineData("fr")]
    [InlineData("it")]
    public void Every_text_used_in_the_code_has_a_translation(string lang)
    {
        var strings = LoadStrings(lang);
        var missing = UsedTexts.Value.Where(t => !strings.ContainsKey(t.Key))
            .Select(t => $"  \"{t.Key}\"  ({t.Value})").ToList();

        Assert.True(missing.Count == 0,
            $"{missing.Count} text(s) without a {lang} translation – add them to Languages/{lang}.json:\n" + string.Join("\n", missing));
    }

    [Theory]
    [InlineData("es")]
    [InlineData("fr")]
    [InlineData("it")]
    public void Keys_appear_only_once(string lang)
    {
        // The loader keeps the last one, so an earlier duplicate is dead text – and a different wording there is a trap.
        var dup = DuplicateKeys(lang);
        Assert.True(dup.Count == 0, $"{lang}.json has keys more than once:\n  " + string.Join("\n  ", dup));
    }

    [Theory]
    [InlineData("es")]
    [InlineData("fr")]
    [InlineData("it")]
    public void Translations_are_not_empty(string lang)
    {
        var empty = LoadStrings(lang).Where(p => string.IsNullOrWhiteSpace(p.Value)).Select(p => p.Key).ToList();
        Assert.True(empty.Count == 0, $"empty {lang} translation(s):\n  " + string.Join("\n  ", empty));
    }

    [Theory]
    [InlineData("es")]
    [InlineData("fr")]
    [InlineData("it")]
    public void Translations_keep_the_placeholders_of_the_english_text(string lang)
    {
        // "{0} min ago" → every {n} of the key must appear in the translation, otherwise string.Format shows a wrong text or throws
        var bad = LoadStrings(lang)
            .Where(p => !Placeholder().Matches(p.Key).Select(m => m.Value).Order()
                          .SequenceEqual(Placeholder().Matches(p.Value).Select(m => m.Value).Order()))
            .Select(p => $"  \"{p.Key}\" → \"{p.Value}\"").ToList();

        Assert.True(bad.Count == 0, $"{lang}: placeholders differ from the English text:\n" + string.Join("\n", bad));
    }

    [Fact]
    public void Language_files_declare_their_own_code()
    {
        foreach (var lang in Languages)
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(ProjectDir.Value, "Languages", lang + ".json")));
            Assert.Equal(lang, doc.RootElement.GetProperty("code").GetString());
            Assert.False(string.IsNullOrWhiteSpace(doc.RootElement.GetProperty("name").GetString()));
        }
    }
}
