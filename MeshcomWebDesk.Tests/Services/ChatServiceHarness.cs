using MeshcomWebDesk.Models;
using MeshcomWebDesk.Services;
using MeshcomWebDesk.Services.Database;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace MeshcomWebDesk.Tests.Services;

/// <summary>Settings monitor with a fixed value (no file watching).</summary>
internal sealed class StaticOptionsMonitor<T>(T value) : IOptionsMonitor<T>
{
    public T CurrentValue { get; } = value;
    public T Get(string? name) => CurrentValue;
    public IDisposable? OnChange(Action<T, string?> listener) => null;
}

internal sealed class NullMonitorSink : IMonitorDataSink
{
    public Task WriteAsync(MeshcomMessage message, CancellationToken ct = default) => Task.CompletedTask;
}

/// <summary>
/// A real <see cref="ChatService"/> in the "legacy single node" mode (no node profiles) with all its collaborators
/// created from the same in-memory settings. Nothing is written to disk except a temp folder for the QRZ cache.
/// </summary>
internal sealed class ChatServiceHarness : IDisposable
{
    public const string MyCallsign = "DH1FR-2";

    private readonly string _dir = Path.Combine(Path.GetTempPath(), "mwd-chat-tests-" + Guid.NewGuid().ToString("N"));
    private int _msgSeq;

    public MeshcomSettings Settings { get; }
    public ChatService Chat { get; }

    /// <summary>The time all test messages are stamped with unless a test passes its own.</summary>
    public static readonly DateTime T0 = new(2026, 12, 22, 12, 0, 0);

    public ChatServiceHarness(Action<MeshcomSettings>? configure = null)
    {
        Directory.CreateDirectory(_dir);
        Settings = new MeshcomSettings { MyCallsign = MyCallsign, DataPath = _dir };
        configure?.Invoke(Settings);

        var opts = new StaticOptionsMonitor<MeshcomSettings>(Settings);
        var qrz  = new QrzService(opts, NullLogger<QrzService>.Instance);
        Chat = new ChatService(opts, NullLogger<ChatService>.Instance, new NullMonitorSink(),
            new WebhookService(opts, NullLogger<WebhookService>.Instance),
            new QsoSummaryService(opts, NullLogger<QsoSummaryService>.Instance, qrz),
            new AttentionService(opts));
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch (IOException) { /* temp folder */ }
    }

    /// <summary>A text message as the UDP parser would produce it.</summary>
    public MeshcomMessage Msg(string from, string to = "*", string text = "hello", string? relayPath = null,
        string srcType = "lora", int? rssi = -100, double? snr = 5.0, DateTime? at = null, string? msgId = "auto") => new()
    {
        From = from, To = to, Text = text, RelayPath = relayPath, SrcType = srcType,
        Rssi = rssi, Snr = snr, Timestamp = at ?? T0,
        // every message gets its own id unless the test wants none ("") or a specific one
        MsgId = msgId == "auto" ? $"{++_msgSeq:X8}" : msgId,
    };

    public static MeshcomMessage Position(string from, double lat, double lon, DateTime? at = null) => new()
    {
        From = from, To = "*", IsPositionBeacon = true, Latitude = lat, Longitude = lon, Altitude = 300,
        SrcType = "lora", Timestamp = at ?? T0,
    };

    public static MeshcomMessage Telemetry(string from, double temp, DateTime? at = null) => new()
    {
        From = from, To = "*", IsTelemetry = true, Temp1 = temp, Humidity = 55, Pressure = 1013,
        SrcType = "lora", Timestamp = at ?? T0,
    };
}
