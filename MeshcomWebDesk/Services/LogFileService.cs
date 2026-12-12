using System.Globalization;
using System.Text;
using Microsoft.Extensions.Options;
using MeshcomWebDesk.Models;

namespace MeshcomWebDesk.Services;

/// <summary>One log file as shown in Settings → Logging.</summary>
public sealed record LogFileInfo(string Name, long Size, DateTime Modified);

/// <summary>One log entry: the line that starts with a timestamp plus its continuation lines (stack trace).</summary>
public sealed record LogEntry(string Text, LogLevelFilter Level);

public enum LogLevelFilter { All = 0, Warnings = 1, Errors = 2 }

/// <summary>
/// Read-only access to the log files for the log viewer in Settings (list, tail with filter, download).
/// Only plain file names inside the two log directories (the Serilog directory and the configured
/// <see cref="MeshcomSettings.LogPath"/>) are reachable – never a path.
/// </summary>
public sealed class LogFileService
{
    /// <summary>Of a huge file only this many bytes at the end are searched.</summary>
    private const long MaxScanBytes = 64L * 1024 * 1024;

    private readonly IOptionsMonitor<MeshcomSettings> _settings;
    private readonly string _resolvedLogPath;

    public LogFileService(IOptionsMonitor<MeshcomSettings> settings, ResolvedLogPath resolvedLogPath)
    {
        _settings = settings;
        _resolvedLogPath = resolvedLogPath.Path;
    }

    private IEnumerable<string> Directories()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var d in new[] { _resolvedLogPath, _settings.CurrentValue.LogPath })
        {
            if (string.IsNullOrWhiteSpace(d)) continue;
            string full;
            try { full = Path.GetFullPath(d); } catch { continue; }
            if (Directory.Exists(full) && seen.Add(full)) yield return full;
        }
    }

    /// <summary>Newest first.</summary>
    public IReadOnlyList<LogFileInfo> List()
    {
        var result = new Dictionary<string, LogFileInfo>(StringComparer.OrdinalIgnoreCase);
        foreach (var dir in Directories())
        {
            try
            {
                foreach (var f in new DirectoryInfo(dir).EnumerateFiles("*.log"))
                    result.TryAdd(f.Name, new LogFileInfo(f.Name, f.Length, f.LastWriteTime));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        return result.Values.OrderByDescending(f => f.Modified).ThenBy(f => f.Name).ToList();
    }

    /// <summary>Full path of a log file by its plain name, or null (unknown, not a *.log, contains a path).</summary>
    public string? Resolve(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)
            || name != Path.GetFileName(name)
            || !name.EndsWith(".log", StringComparison.OrdinalIgnoreCase))
            return null;
        foreach (var dir in Directories())
        {
            var p = Path.Combine(dir, name);
            if (File.Exists(p)) return p;
        }
        return null;
    }

    /// <summary>Opens for reading while the logger still writes to the file.</summary>
    public FileStream? OpenRead(string? name)
    {
        if (Resolve(name) is not { } path) return null;
        try { return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete); }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    /// <summary>
    /// The last <paramref name="maxEntries"/> entries that match the filters. Streams the file, so memory
    /// use stays bounded by <paramref name="maxEntries"/>.
    /// </summary>
    public (IReadOnlyList<LogEntry> Entries, int Matches, bool Truncated)? Tail(
        string? name, int maxEntries, string? contains, LogLevelFilter level)
    {
        using var stream = OpenRead(name);
        if (stream is null) return null;

        var truncated = false;
        if (stream.Length > MaxScanBytes)
        {
            stream.Seek(-MaxScanBytes, SeekOrigin.End);
            truncated = true;
        }

        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        if (truncated) reader.ReadLine(); // starts in the middle of a line

        var queue = new Queue<LogEntry>();
        var matches = 0;
        var text = new StringBuilder();
        var entryLevel = LogLevelFilter.All;
        var hasEntry = false;

        void Flush()
        {
            if (!hasEntry) return;
            var s = text.ToString();
            text.Clear();
            hasEntry = false;
            if (level == LogLevelFilter.Warnings && entryLevel == LogLevelFilter.All) return;
            if (level == LogLevelFilter.Errors && entryLevel != LogLevelFilter.Errors) return;
            if (!string.IsNullOrEmpty(contains)
                && s.IndexOf(contains, StringComparison.OrdinalIgnoreCase) < 0) return;
            matches++;
            queue.Enqueue(new LogEntry(s, entryLevel));
            if (queue.Count > maxEntries) queue.Dequeue();
        }

        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            if (StartsEntry(line))
            {
                Flush();
                hasEntry = true;
                entryLevel = LevelOf(line);
                text.Append(line);
            }
            else if (hasEntry)
            {
                text.Append('\n').Append(line);
            }
            else
            {
                // Plain text without a timestamp (console-*.log): every line is its own entry.
                hasEntry = true;
                entryLevel = LogLevelFilter.All;
                text.Append(line);
                Flush();
            }
        }
        Flush();

        return (queue.ToList(), matches, truncated);
    }

    /// <summary>Serilog line: "2026-12-11 08:15:00.123 +01:00 [INF] …".</summary>
    private static bool StartsEntry(string line) =>
        line.Length > 23
        && char.IsDigit(line[0]) && char.IsDigit(line[3]) && line[4] == '-' && line[7] == '-' && line[10] == ' '
        && DateTime.TryParseExact(line.AsSpan(0, 19), "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out _);

    private static LogLevelFilter LevelOf(string line)
    {
        // The level tag follows the offset: "… +01:00 [WRN] …" – look only at the start of the line.
        var head = line.Length > 50 ? line.AsSpan(0, 50) : line.AsSpan();
        if (head.Contains("[ERR]", StringComparison.Ordinal) || head.Contains("[FTL]", StringComparison.Ordinal))
            return LogLevelFilter.Errors;
        if (head.Contains("[WRN]", StringComparison.Ordinal)) return LogLevelFilter.Warnings;
        return LogLevelFilter.All;
    }
}
