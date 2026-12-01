using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using MeshcomWebDesk.Models;
using Microsoft.Extensions.Options;

namespace MeshcomWebDesk.Services;

/// <summary>
/// Operator names from the MeshCom gateway dashboards (<c>nodes.html</c>, column "Operator"), so the MH list can show
/// a name without a QRZ.com account. The column is free text typed on the node: it holds first names, but also places,
/// locators, frequencies and device texts, so <see cref="TryCleanName"/> only accepts what looks like a first name.
/// The data is public, kept in memory only and loaded on demand (at most every 30 minutes).
/// </summary>
public sealed class OperatorNameService
{
    private static readonly TimeSpan MaxAge = TimeSpan.FromMinutes(30);

    private static readonly Regex TableRowRegex = new(@"<tr>(?<cells>.*?)</tr>", RegexOptions.Compiled | RegexOptions.Singleline);
    private static readonly Regex CellRegex     = new(@"<t[dh][^>]*>(?<v>.*?)</t[dh]>", RegexOptions.Compiled | RegexOptions.Singleline);
    private static readonly Regex TagRegex      = new(@"<[^>]+>", RegexOptions.Compiled);

    // Club / relay callsigns (DB0SAC, OE1XYZ-like with a 0 as the number): their Operator field holds the place, not a person.
    private static readonly Regex ClubCallRegex = new(@"^[A-Z]{1,2}0[A-Z]{1,3}$", RegexOptions.Compiled);

    // Words that mark a device / node description rather than a person.
    private static readonly string[] NotNameWords =
    [
        "meshcom", "gateway", "node", "repeater", "relay", "digi", "aprs", "lora", "mhz", "wifi", "rak", "heltec",
        "tbeam", "lilygo", "esp", "bluetooth", "test", "mobile", "portable", "station", "home", "club", "dok",
    ];

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IOptionsMonitor<MeshcomSettings> _settings;
    private readonly ILogger<OperatorNameService> _logger;

    private volatile Dictionary<string, string> _names = new(StringComparer.OrdinalIgnoreCase);
    private long _loadedTicks;
    private int  _loading;

    /// <summary>Raised after a refresh that changed the names, so open pages can repaint.</summary>
    public event Action? Changed;

    public OperatorNameService(IHttpClientFactory httpClientFactory, IOptionsMonitor<MeshcomSettings> settings,
        ILogger<OperatorNameService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _settings          = settings;
        _logger            = logger;
    }

    /// <summary>True once at least one name is known.</summary>
    public bool HasData => _names.Count > 0;

    /// <summary>Name for a callsign (SSID is ignored), or null when none is known.</summary>
    public string? GetName(string callsign)
    {
        var bare = Bare(callsign);
        return bare.Length > 0 && _names.TryGetValue(bare, out var n) ? n : null;
    }

    /// <summary>Starts a background refresh when the data is older than 30 minutes; returns at once.</summary>
    public void EnsureFresh()
    {
        var age = DateTime.UtcNow.Ticks - Interlocked.Read(ref _loadedTicks);
        if (age < MaxAge.Ticks) return;
        _ = RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        if (Interlocked.CompareExchange(ref _loading, 1, 0) != 0) return;
        try
        {
            // Set before loading, so a failure is retried only after MaxAge.
            Interlocked.Exchange(ref _loadedTicks, DateTime.UtcNow.Ticks);
            var best = new Dictionary<string, (int Ssid, string Name)>(StringComparer.OrdinalIgnoreCase);
            foreach (var url in GatewayService.ResolveUrls(_settings.CurrentValue))
            {
                var nodesUrl = Regex.Replace(url, @"rakgw\.html", "nodes.html", RegexOptions.IgnoreCase);
                if (nodesUrl == url) continue;
                await FetchIntoAsync(nodesUrl, best);
            }

            var result = new Dictionary<string, string>(best.Count, StringComparer.OrdinalIgnoreCase);
            foreach (var (call, v) in best) result[call] = v.Name;
            var old = _names;
            var changed = result.Count != old.Count || result.Any(kv => !old.TryGetValue(kv.Key, out var o) || o != kv.Value);
            _names = result;
            _logger.LogDebug("OperatorNameService: {Count} operator names loaded.", result.Count);
            if (changed) Changed?.Invoke();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "OperatorNameService: refresh failed.");
        }
        finally
        {
            Interlocked.Exchange(ref _loading, 0);
        }
    }

    private async Task FetchIntoAsync(string url, Dictionary<string, (int Ssid, string Name)> best)
    {
        try
        {
            using var client = _httpClientFactory.CreateClient("MeshcomGateway");
            var html = Decode(await client.GetByteArrayAsync(url));
            ParseInto(html, best);
        }
        catch (Exception ex)
        {
            _logger.LogDebug("OperatorNameService: could not read {Url}: {Message}", url, ex.Message);
        }
    }

    /// <summary>The dashboards do not always send UTF-8 (umlauts arrive as invalid bytes): UTF-8 first, else Latin-1.</summary>
    internal static string Decode(byte[] bytes)
    {
        try { return new UTF8Encoding(false, true).GetString(bytes); }
        catch (DecoderFallbackException) { return Encoding.Latin1.GetString(bytes); }
    }

    /// <summary>
    /// Reads the table: the columns are found by their header text (CALL, Operator), not by position.
    /// Per bare callsign the lowest SSID with an acceptable name wins (private nodes use low SSIDs, gateways high ones).
    /// </summary>
    internal static void ParseInto(string html, Dictionary<string, (int Ssid, string Name)> best)
    {
        int callIdx = -1, opIdx = -1;
        foreach (Match row in TableRowRegex.Matches(html))
        {
            var cells = CellRegex.Matches(row.Groups["cells"].Value);
            if (cells.Count == 0) continue;

            if (callIdx < 0 || opIdx < 0)
            {
                // Header row: look for the two column titles.
                for (var i = 0; i < cells.Count; i++)
                {
                    var h = Text(cells[i].Groups["v"].Value);
                    if (h.Equals("CALL", StringComparison.OrdinalIgnoreCase)) callIdx = i;
                    else if (h.Equals("Operator", StringComparison.OrdinalIgnoreCase)) opIdx = i;
                }
                continue;
            }
            if (cells.Count <= Math.Max(callIdx, opIdx)) continue;

            var call = Text(cells[callIdx].Groups["v"].Value);
            if (!TryCleanName(Text(cells[opIdx].Groups["v"].Value), call, out var name)) continue;

            var bare = Bare(call);
            var ssid = Ssid(call);
            if (bare.Length == 0) continue;
            if (!best.TryGetValue(bare, out var old) || ssid < old.Ssid)
                best[bare] = (ssid, name);
        }
    }

    private static string Text(string cell) =>
        Regex.Replace(WebUtility.HtmlDecode(TagRegex.Replace(cell, "")), @"\s+", " ").Trim();

    private static string Bare(string callsign)
    {
        var c = (callsign ?? "").Trim().ToUpperInvariant();
        var dash = c.IndexOf('-');
        return dash >= 0 ? c[..dash] : c;
    }

    private static int Ssid(string callsign)
    {
        var dash = callsign.IndexOf('-');
        return dash >= 0 && int.TryParse(callsign[(dash + 1)..], out var n) ? n : 0;
    }

    /// <summary>
    /// True when the text looks like a person's first name: 3–20 letters (one or two words of 3+ letters), no digits,
    /// not the callsign itself, no device / node words, and not from a club / relay callsign (DB0xxx). Upper-case text is shown in normal case ("HANS" → "Hans").
    /// Places are indistinguishable from names, so the result is only ever a display hint.
    /// </summary>
    internal static bool TryCleanName(string raw, string callsign, out string name)
    {
        name = "";
        var s = (raw ?? "").Trim();
        if (s.Length is < 3 or > 20) return false;
        if (ClubCallRegex.IsMatch(Bare(callsign))) return false;
        if (s.Contains('�') || s.Contains('?')) return false;                              // broken encoding
        if (s.Any(c => !(char.IsLetter(c) || c is ' ' or '-' or '.' or '\''))) return false;   // digits, symbols, slashes
        if (Bare(s) == Bare(callsign)) return false;
        var words = s.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length is 0 or > 2 || words.Any(w => w.Length < 3)) return false;
        var lower = s.ToLowerInvariant();
        if (NotNameWords.Any(w => lower.Contains(w))) return false;

        if (s.All(c => !char.IsLetter(c) || char.IsUpper(c)) || s.All(c => !char.IsLetter(c) || char.IsLower(c)))
            s = string.Join(' ', words.Select(w => char.ToUpperInvariant(w[0]) + w[1..].ToLowerInvariant()));
        name = s;
        return true;
    }
}
