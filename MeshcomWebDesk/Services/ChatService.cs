using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using MeshcomWebDesk.Helpers;
using MeshcomWebDesk.Models;
using MeshcomWebDesk.Services.Database;

namespace MeshcomWebDesk.Services;

/// <summary>
/// Manages chat tabs and routes messages to the correct conversation.
/// Thread-safe singleton shared across all Blazor circuits.
/// </summary>
public class ChatService
{
    // ── Per-node state ────────────────────────────────────────────────────
    /// <summary>
    /// Holds all mutable state that is scoped per Node.
    /// Key = NodeProfile.Id, or <see cref="Guid.Empty"/> for legacy single-node mode.
    /// </summary>
    private sealed class NodeState
    {
        public ConcurrentDictionary<string, ChatTab>      Tabs       { get; } = new(StringComparer.OrdinalIgnoreCase);
        public ConcurrentDictionary<string, HeardStation> MhList     { get; } = new(StringComparer.OrdinalIgnoreCase);
        public List<MeshcomMessage>                        Messages   { get; } = [];
        public string                                      ActiveTabKey { get; set; } = string.Empty;
        /// <summary>User-defined tab display order (list of tab keys). Empty = natural insertion order.</summary>
        public List<string>                                TabOrder   { get; set; } = [];
    }

    private readonly ConcurrentDictionary<Guid, NodeState> _nodeState = new();

    /// <summary>Returns (or lazily creates) the state bucket for a concrete <paramref name="nodeId"/>.
    /// Passing <c>null</c> uses <see cref="Guid.Empty"/> (legacy single-node fallback).</summary>
    private NodeState GetState(Guid? nodeId) => _nodeState.GetOrAdd(nodeId ?? Guid.Empty, _ => new NodeState());

    /// <summary>Returns the state for the primary node (or Guid.Empty in legacy mode).
    /// When transitioning from legacy single-node mode to multi-node (i.e. the first
    /// NodeProfile is added), the existing Guid.Empty bucket is migrated into the new
    /// primary-node bucket so that tabs and messages are preserved.</summary>
    private NodeState GetPrimaryState()
    {
        var primaryId = _nodeManager?.PrimaryNode?.Id;
        // Legacy mode (no node profile) → Guid.Empty bucket.
        var key = primaryId ?? Guid.Empty;
        var primaryState = GetState(key);

        // Fold every other bucket into the primary one when it is no longer a live node:
        //  • Guid.Empty once a primary profile exists (legacy → single/multi-node transition),
        //  • buckets of deleted/re-created node profiles when at most one node is configured
        //    (each re-created profile gets a new Id, which would otherwise strand its tabs/MH).
        // This must not depend on the primary bucket being empty – a packet may already have
        // created it – nor on tabs/messages existing, otherwise MH list and map would be lost.
        var configuredIds = _settings.Nodes.Select(n => n.Id).ToHashSet();
        bool adoptStrays = _settings.Nodes.Count <= 1;
        List<Guid>? sources = null;
        foreach (var (id, st) in _nodeState)
        {
            if (id == key) continue;
            bool isLegacy = id == Guid.Empty;
            bool adopt    = isLegacy || (adoptStrays && !configuredIds.Contains(id));
            if (!adopt || (st.Tabs.IsEmpty && st.Messages.Count == 0 && st.MhList.IsEmpty)) continue;
            (sources ??= []).Add(id);
        }
        if (sources is null) return primaryState;

        lock (_lock)
        {
            foreach (var id in sources)
            {
                if (!_nodeState.TryGetValue(id, out var src)) continue;
                MergeState(primaryState, src);
                src.Tabs.Clear();
                src.Messages.Clear();
                src.MhList.Clear();
                if (id != Guid.Empty) _nodeState.TryRemove(id, out _);
                _logger.LogInformation("Merged node state {SourceId} into primary node {PrimaryId}", id, key);
            }
        }
        return primaryState;
    }

    /// <summary>Merges <paramref name="src"/> into <paramref name="dst"/> (older data first, duplicates skipped).</summary>
    private static void MergeState(NodeState dst, NodeState src)
    {
        static string MsgKey(MeshcomMessage m) => $"{m.Timestamp.Ticks}|{m.From}|{m.To}|{m.Text}";

        foreach (var kv in src.Tabs)
        {
            if (!dst.Tabs.TryAdd(kv.Key, kv.Value) && dst.Tabs.TryGetValue(kv.Key, out var existing))
            {
                var have = existing.Messages.Select(MsgKey).ToHashSet();
                existing.Messages.AddRange(kv.Value.Messages.Where(m => !have.Contains(MsgKey(m))));
                existing.Messages.Sort((x, y) => x.Timestamp.CompareTo(y.Timestamp));
                existing.MessageCount = existing.Messages.Count;
            }
        }
        var haveMon = dst.Messages.Select(MsgKey).ToHashSet();
        dst.Messages.AddRange(src.Messages.Where(m => !haveMon.Contains(MsgKey(m))));
        dst.Messages.Sort((x, y) => x.Timestamp.CompareTo(y.Timestamp));

        if (dst.TabOrder.Count == 0) dst.TabOrder = src.TabOrder.ToList();
        if (string.IsNullOrEmpty(dst.ActiveTabKey)) dst.ActiveTabKey = src.ActiveTabKey;
        foreach (var kv in src.MhList) dst.MhList.TryAdd(kv.Key, kv.Value);
    }

    /// <summary>Resolves <paramref name="nodeId"/> to its state bucket:
    /// <c>null</c> → primary node; explicit Guid → that node's bucket.</summary>
    private NodeState ResolveState(Guid? nodeId) =>
        nodeId is null || nodeId == _nodeManager?.PrimaryNode?.Id ? GetPrimaryState() : GetState(nodeId);

    /// <summary>Returns the bucket key that <see cref="ResolveState"/> maps <paramref name="nodeId"/> to:
    /// <c>null</c> collapses to the primary node's Id (or <see cref="Guid.Empty"/> in legacy mode),
    /// so packets from unknown IPs and packets from the primary node share one dedup scope.</summary>
    private Guid ResolveBucketId(Guid? nodeId) =>
        nodeId ?? _nodeManager?.PrimaryNode?.Id ?? Guid.Empty;

    /// <summary>True when <paramref name="nodeId"/> refers to the primary (or only) node.</summary>
    private bool IsPrimaryNode(Guid? nodeId)
    {
        if (nodeId is null || nodeId == Guid.Empty) return true;   // legacy single-node mode
        var primaryId = _nodeManager?.PrimaryNode?.Id;
        return primaryId is null || primaryId == nodeId;
    }

    // ── Shortcuts to the legacy/primary state (Guid.Empty) ───────────────
    private ConcurrentDictionary<string, ChatTab>      _tabs    => GetState(Guid.Empty).Tabs;
    private ConcurrentDictionary<string, HeardStation> _mhList  => GetState(Guid.Empty).MhList;
    private List<MeshcomMessage>                        _allMessages => GetState(Guid.Empty).Messages;

    private readonly object _lock = new();
    private MeshcomSettings _settings;
    private readonly ILogger<ChatService> _logger;
    private readonly IMonitorDataSink _sink;
    private readonly WebhookService   _webhook;
    private readonly QsoSummaryService _qsoSummary;
    private readonly AttentionService  _attention;
    private MqttService?      _mqtt;
    private NodeManager?      _nodeManager;

    /// <summary>
    /// Rolling deduplication cache.
    /// Every message is registered under two kinds of keys:
    /// a global key ("mid:…" / "seq:{From}:{SeqNr}" / "txt:{From}:{To}:{Text}") that tracks
    /// whether ANY node already delivered the message (gates one-time side effects), and the
    /// same key prefixed with the state-bucket Guid that tracks whether THIS node's bucket
    /// already stored it (gates tab/monitor insertion, so each node keeps its own copy).
    /// Value = time of first receipt. Entries older than <see cref="DedupWindow"/> are pruned on each check.
    /// </summary>
    private readonly Dictionary<string, DateTime> _seenMessageKeys = new(StringComparer.OrdinalIgnoreCase);
    private static readonly TimeSpan DedupWindow = TimeSpan.FromMinutes(30);

    /// <summary>
    /// Outgoing pings awaiting a "Pong!" reply, keyed by "{bucketId}:{partner}" → the outgoing ping message.
    /// Storing the message itself (not just its timestamp) lets the matching incoming Pong also read
    /// <see cref="MeshcomMessage.AckRoundTrip"/> if the ACK has already arrived (see <see cref="AddIncomingMessage"/>).
    /// Entries older than <see cref="PingTimeout"/> are ignored and overwritten by the next ping.
    /// </summary>
    private readonly ConcurrentDictionary<string, MeshcomMessage> _pendingPings = new(StringComparer.OrdinalIgnoreCase);
    private static readonly TimeSpan PingTimeout = TimeSpan.FromMinutes(5);

    private static string PendingPingKey(Guid bucketId, string partner) => $"{bucketId}:{partner.Trim()}";

    /// <summary>True for the bare bot ping command (">ping" or "--ping"); a plain "ping" is ordinary text.</summary>
    private static bool IsPingText(string text) => MeshcomWebDesk.Services.Bot.BotCommandService.IsPing(text);

    /// <summary>Raised when a message is added or a tab changes.</summary>
    public event Action? OnChange;

    /// <summary>
    /// Raised when a node-echo timeout occurred – an outgoing UDP packet was
    /// not confirmed by the node within the expected time window.
    /// </summary>
    public event Action? OnEchoTimeout;

    /// <summary>Triggers an echo-timeout notification to all subscribers (e.g. Chat UI).</summary>
    public void NotifyEchoTimeout() => OnEchoTimeout?.Invoke();

    /// <summary>
    /// Raised only when the MH list itself changes (station added, removed, position or
    /// telemetry updated). Map and MH-page subscribe to this instead of <see cref="OnChange"/>
    /// to avoid rebuilding on every chat message.
    /// </summary>
    public event Action? OnMhChange;

    /// <summary>
    /// Raised for every received packet of the primary node (message, position, telemetry, ACK)
    /// right after it was parsed – used by the map's live view to show who sent to whom.
    /// </summary>
    public event Action<MeshcomMessage>? OnPacketHeard;

    /// <summary>
    /// Raised when a brand-new direct (1:1) tab is created by an incoming message.
    /// The argument is the remote callsign. Not raised for broadcast (*) or group (#) tabs,
    /// and not raised when tabs are restored from a snapshot or opened manually.
    /// </summary>
    public event Action<string, MeshcomMessage>? OnNewDirectTab;

    /// <summary>
    /// Raised for every incoming direct message addressed to our own callsign,
    /// regardless of whether the tab already exists. Used for voice announcements.
    /// Arguments: sender callsign, the message.
    /// </summary>
    public event Action<string, MeshcomMessage>? OnDirectMessage;

    /// <summary>
    /// Raised whenever a brand-new direct (1:1) tab is created, both by incoming messages
    /// and by manual tab opening. Not raised for broadcast (*) or group (#) tabs.
    /// </summary>
    public event Action<string>? OnNewTab;

    /// <summary>
    /// Raised when an incoming direct message addressed to us starts with "--" (bot command).
    /// Fired after the message is recorded in the tab so the bot reply appears after it.
    /// </summary>
    public event Action<MeshcomMessage>? OnBotCommand;

    /// <summary>
    /// Raised when an incoming packet's sender matches a <see cref="MeshcomSettings.WatchCallsigns"/> entry.
    /// Arguments: received callsign (as-is), the triggering message.
    /// </summary>
    public event Action<string, MeshcomMessage>? OnWatchlistHit;

    /// <summary>Raised when a text message arrives in a group listed in <see cref="MeshcomSettings.WatchGroups"/> (group, sender, message).</summary>
    public event Action<string, string, MeshcomMessage>? OnWatchGroupHit;

    /// <summary>
    /// Raised once per incoming group message that mentions one of our callsigns ("@DH1FR-4"), when
    /// <see cref="MeshcomSettings.MentionAlertEnabled"/> is on. Arguments: tab key (e.g. "#262"), sender, message.
    /// </summary>
    public event Action<string, string, MeshcomMessage>? OnMentionHit;

    /// <summary>
    /// Raised when a group message is detected as a CQ call (own callsign excluded).
    /// Arguments: sender callsign, group number (e.g. "262"), the raw message text.
    /// </summary>
    public event Action<string, string, string>? OnCqHeard;

    /// <summary>UTC timestamp of the last outgoing transmission. Null if no message has been sent yet.</summary>
    public DateTime? LastTxTime { get; private set; }

    /// <summary>
    /// Remaining cooldown in seconds (0 when ready to transmit).
    /// Calculated from <see cref="LastTxTime"/> and <c>TxCooldownSeconds</c> in settings.
    /// </summary>
    public int TxCooldownRemaining =>
        LastTxTime is { } t && _settings.TxCooldownSeconds > 0
            ? Math.Max(0, Math.Max(5, _settings.TxCooldownSeconds) - (int)(DateTime.UtcNow - t).TotalSeconds)
            : 0;

    /// <summary>Records the current UTC time as the last transmission time.</summary>
    public void RecordTx() => LastTxTime = DateTime.UtcNow;

    // A real CQ call opens the message: "CQ de OE6TZD", "cq cq de DF7AX", "IY6GM CQ 144300", "cQ DO7PAW".
    // A message that only talks ABOUT CQ ("is that a CQ?", "this was no CQ") is not a call. So "CQ" must be
    //  - a standalone token (not "CQ/DL", "CQ-DL" - the magazine),
    //  - among the first CqMaxLeadingTokens words (a leading callsign is fine),
    //  - not followed directly by '?' (that asks about CQ, it does not call),
    //  - not preceded by an article / negation ("a CQ", "no CQ", "kein CQ").
    private const int CqMaxLeadingTokens = 3;
    private static readonly HashSet<string> CqBlockingWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "a", "an", "the", "this", "that", "no", "not", "any", "your", "my",
        "ein", "eine", "einen", "der", "die", "das", "dieser", "kein", "keine", "nicht", "dein", "mein",
        "un", "una", "le", "la", "el", "il", "lo", "ce", "cette", "pas", "ningun", "nessun"
    };

    internal static bool IsCqCall(string text)
    {
        var tokens = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var limit = Math.Min(tokens.Length, CqMaxLeadingTokens);
        for (var i = 0; i < limit; i++)
        {
            // "CQ," / "CQ:" / "(CQ" still count, "CQ?" / "CQ/DL" / "CQ-DL" do not
            var t = tokens[i].Trim(',', '.', ':', ';', '!', '(', ')', '"', '\'', '*');
            if (!t.Equals("CQ", StringComparison.OrdinalIgnoreCase)) continue;
            if (tokens[i].Contains('?')) return false;
            if (i > 0 && CqBlockingWords.Contains(tokens[i - 1].Trim(',', '.', ':', ';', '!', '(', ')', '"', '\'')))
                return false;
            return true;
        }
        return false;
    }

    /// <summary>
    /// The key of the last tab the user actively selected.
    /// Persisted in memory (singleton lifetime) so Chat.razor can restore it
    /// immediately in OnInitialized without requiring JS interop.
    /// Use <see cref="GetActiveTabKey"/> / <see cref="SetActiveTabKey"/> for node-scoped access.
    /// </summary>
    public string ActiveTabKey
    {
        get => GetState(Guid.Empty).ActiveTabKey;
        set => GetState(Guid.Empty).ActiveTabKey = value;
    }

    public string GetActiveTabKey(Guid? nodeId) => ResolveState(nodeId).ActiveTabKey;
    public void   SetActiveTabKey(Guid? nodeId, string key) => ResolveState(nodeId).ActiveTabKey = key;

    public ChatService(IOptionsMonitor<MeshcomSettings> settings, ILogger<ChatService> logger, IMonitorDataSink sink, WebhookService webhook, QsoSummaryService qsoSummary, AttentionService attention)
    {
        _settings   = settings.CurrentValue;
        _logger     = logger;
        _sink       = sink;
        _webhook    = webhook;
        _qsoSummary = qsoSummary;
        _attention  = attention;
        settings.OnChange(s => _settings = s);
        _attention.OnAttended += (nodeId, key) => MarkAttended(nodeId, key);
    }

    /// <summary>Injects MqttService after construction to break the circular dependency.</summary>
    public void SetMqttService(MqttService mqtt) => _mqtt = mqtt;

    /// <summary>Injects NodeManager after construction to break the circular dependency.</summary>
    public void SetNodeManager(NodeManager nodeManager) => _nodeManager = nodeManager;

    /// <summary>All open tabs (legacy/primary node).</summary>
    public IReadOnlyList<ChatTab> Tabs => GetTabs(null);

    /// <summary>All open tabs for a specific node.</summary>
    public IReadOnlyList<ChatTab> GetTabs(Guid? nodeId)
    {
        lock (_lock)
        {
            return ResolveState(nodeId).Tabs.Values.ToList();
        }
    }

    /// <summary>Callsign-SSIDs of all open direct tabs across all nodes (no broadcast or group tabs).</summary>
    public IReadOnlyCollection<string> GetOpenDirectCalls()
    {
        var calls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var st in _nodeState.Values)
            foreach (var key in st.Tabs.Keys)
                if (key != "*" && !key.StartsWith('#'))
                    calls.Add(key);
        return calls;
    }

    /// <summary>
    /// Stations seen only as a relay hop in a packet path (not as its originator) are not in the
    /// MH list. Their last sighting is kept here so the online indicator can still use it.
    /// Direct = last hop of the path, i.e. the station our node actually received from.
    /// </summary>
    private readonly ConcurrentDictionary<string, (DateTime Time, bool Direct)> _relaySeen =
        new(StringComparer.OrdinalIgnoreCase);

    // ── KISS relay paths with a clamped SSID ("DH1FR-?") ────────────────────────────────────
    // The same packet usually arrives a second time via ext-udp with the complete path. The first (KISS) copy is
    // already stored by then and the second one is dropped as a duplicate, so its path is used to repair the stored one.

    private sealed record ClampedPath(MeshcomMessage Message, Guid? NodeId, DateTime At);

    private readonly ConcurrentDictionary<string, ClampedPath> _clampedPaths = new();
    private static readonly TimeSpan ClampedPathWindow = TimeSpan.FromSeconds(90);

    private static bool HasUnknownHop(string? path) =>
        path != null && path.Contains("-?", StringComparison.Ordinal);

    private static string ClampedKey(MeshcomMessage m, Guid? nodeId) =>
        $"{nodeId:N}|{m.From}|{m.Text}";

    private void RegisterClampedPath(MeshcomMessage message, Guid? nodeId)
    {
        if (!HasUnknownHop(message.RelayPath) || string.IsNullOrEmpty(message.From)) return;
        var cutoff = DateTime.Now - ClampedPathWindow;
        foreach (var kv in _clampedPaths)
            if (kv.Value.At < cutoff) _clampedPaths.TryRemove(kv.Key, out _);
        _clampedPaths[ClampedKey(message, nodeId)] = new ClampedPath(message, nodeId, DateTime.Now);
    }

    /// <summary>True when <paramref name="full"/> is the complete version of <paramref name="partial"/> (same length, same calls except the "-?" hops).</summary>
    private static bool IsCompletionOf(string full, string partial)
    {
        var f = full.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var p = partial.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (f.Length != p.Length) return false;
        for (var i = 0; i < f.Length; i++)
        {
            if (string.Equals(f[i], p[i], StringComparison.OrdinalIgnoreCase)) continue;
            if (!p[i].EndsWith("-?", StringComparison.Ordinal)) return false;
            var baseCall = p[i][..^1];   // "DH1FR-"
            if (!f[i].StartsWith(baseCall, StringComparison.OrdinalIgnoreCase)) return false;
            if (!int.TryParse(f[i].AsSpan(baseCall.Length), out var ssid) || ssid < 15) return false;
        }
        return true;
    }

    private void TryRepairClampedPath(MeshcomMessage incoming, Guid? nodeId)
    {
        if (_clampedPaths.IsEmpty || string.IsNullOrEmpty(incoming.RelayPath) || HasUnknownHop(incoming.RelayPath)) return;
        if (!_clampedPaths.TryGetValue(ClampedKey(incoming, nodeId), out var pending)) return;
        var stored  = pending.Message;
        var oldPath = stored.RelayPath;
        if (oldPath is null || DateTime.Now - pending.At > ClampedPathWindow || !IsCompletionOf(incoming.RelayPath, oldPath)) return;
        _clampedPaths.TryRemove(ClampedKey(incoming, nodeId), out _);

        var newPath = incoming.RelayPath;
        _logger.LogDebug("Relay path repaired from the full copy: {Old} -> {New}", oldPath, newPath);
        stored.RelayPath = newPath;
        if (stored.DigipeaterPath != null)
            stored.DigipeaterPath = string.Join(",", newPath.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Skip(1));

        bool mhChanged = false;
        var mh = GetPrimaryState().MhList;
        if (IsPrimaryNode(nodeId) && mh.TryGetValue(stored.From, out var station))
        {
            if (station.LastRelayPath == oldPath) { station.LastRelayPath = newPath; mhChanged = true; }
            lock (station.RelayPathHistory)
            {
                var wrong = station.RelayPathHistory.FirstOrDefault(p => p.Path == oldPath);
                if (wrong is not null)
                {
                    var right = station.RelayPathHistory.FirstOrDefault(p => p.Path == newPath);
                    if (right is null) wrong.Path = newPath;
                    else
                    {
                        right.Count    += wrong.Count;
                        right.LastSeen  = right.LastSeen > wrong.LastSeen ? right.LastSeen : wrong.LastSeen;
                        station.RelayPathHistory.Remove(wrong);
                    }
                    mhChanged = true;
                }
            }
        }
        RecordRelaySightings(stored);
        if (mhChanged) OnMhChange?.Invoke();
        NotifyChange();
    }

    private void RecordRelaySightings(MeshcomMessage message)
    {
        if (string.IsNullOrEmpty(message.RelayPath)) return;
        var hops = message.RelayPath.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var own  = _nodeManager?.GetPrimaryCallsign() ?? _settings.MyCallsign;
        for (var i = 1; i < hops.Length; i++)   // index 0 = originator, handled by the MH list
        {
            if (string.Equals(hops[i], own, StringComparison.OrdinalIgnoreCase)) continue;
            if (hops[i].EndsWith("-?", StringComparison.Ordinal)) continue;   // clamped SSID from KISS, real call unknown
            var direct = i == hops.Length - 1;
            _relaySeen.AddOrUpdate(hops[i],
                (message.Timestamp, direct),
                (_, old) => message.Timestamp >= old.Time
                    ? (message.Timestamp, direct || (message.Timestamp == old.Time && old.Direct))
                    : old);
        }
    }

    /// <summary>Last time the callsign-SSID was seen as a relay hop (null if never).</summary>
    public (DateTime Time, bool Direct)? GetRelaySeen(string callsign) =>
        _relaySeen.TryGetValue(callsign, out var v) ? v : null;

    /// <summary>MH-list entry of a node for the given callsign-SSID, or null.</summary>
    public HeardStation? GetHeardStation(Guid? nodeId, string callsign) =>
        ResolveState(nodeId).MhList.TryGetValue(callsign, out var s) ? s : null;

    /// <summary>Returns the persisted tab order for a node. Empty list = no saved order.</summary>
    public IReadOnlyList<string> GetTabOrder(Guid? nodeId)
    {
        lock (_lock) { return ResolveState(nodeId).TabOrder.ToList(); }
    }

    /// <summary>Saves the tab order for a node so it survives the next snapshot cycle.</summary>
    public void SetTabOrder(Guid? nodeId, IEnumerable<string> order)
    {
        lock (_lock) { ResolveState(nodeId).TabOrder = [.. order]; }
    }

    /// <summary>All messages sorted newest-first (legacy/primary node).</summary>
    public IReadOnlyList<MeshcomMessage> AllMessages => GetAllMessages(null);

    /// <summary>All messages sorted newest-first for a specific node.
    /// Passing <c>null</c> resolves to the primary node (same as <see cref="GetPrimaryState"/>).</summary>
    public IReadOnlyList<MeshcomMessage> GetAllMessages(Guid? nodeId)
    {
        lock (_lock)
        {
            return ResolveState(nodeId).Messages.OrderByDescending(m => m.Timestamp).ToList();
        }
    }

    /// <summary>Most recently heard stations (primary node only), sorted by last heard descending.</summary>
    public IReadOnlyList<HeardStation> MhList => GetPrimaryState().MhList.Values.OrderByDescending(s => s.LastHeard).ToList();

    /// <summary>Sort column key for the MH list view. Persists across navigation.</summary>
    public string MhSortColumn { get; set; } = "LastHeard";
    /// <summary>Sort direction for the MH list view. Persists across navigation.</summary>
    public bool MhSortAscending { get; set; } = false;

    /// <summary>Most recently heard stations for a specific node, sorted by last heard descending.</summary>
    public IReadOnlyList<HeardStation> GetMhList(Guid? nodeId) =>
        ResolveState(nodeId).MhList.Values.OrderByDescending(s => s.LastHeard).ToList();

    /// <summary>
    /// Route an incoming message to the correct tab. Creates tab automatically if needed.
    /// Duplicate packets (same sender + sequence number within <see cref="DedupWindow"/>) are silently dropped.
    /// </summary>
    public void AddIncomingMessage(MeshcomMessage message) => AddIncomingMessage(message, message.NodeId);

    /// <summary>Node-scoped variant: routes the message into the state of <paramref name="nodeId"/>.</summary>
    public void AddIncomingMessage(MeshcomMessage message, Guid? nodeId)
    {
        var state = ResolveState(nodeId);

        // Deduplication: Meshcom 4.0 may deliver the same packet multiple times via different
        // mesh routes. Scoped per state bucket so every node that heard the message keeps its
        // own copy; isFirstReceipt marks the very first copy across all nodes and gates
        // one-time side effects (webhook, MQTT, watchlist, CQ) below.
        // A copy that carries the complete relay path repairs a KISS copy stored earlier with "-?" hops.
        TryRepairClampedPath(message, nodeId);

        if (IsDuplicate(message, ResolveBucketId(nodeId), out bool isFirstReceipt))
        {
            _logger.LogDebug("Duplicate message suppressed: Node={NodeId} From={From} Seq={Seq} Text={Text}",
                nodeId, message.From, message.SequenceNumber, message.Text);
            return;
        }

        RegisterClampedPath(message, nodeId);

        // Blacklisted sender: monitor only – no tab, notifications, bot, webhook or watchlist.
        if (IsBlacklisted(message.From))
        {
            bool bhChanged = IsPrimaryNode(nodeId) && UpdateMhList(message, GetPrimaryState());
            lock (_lock) { AppendToMonitor(message, state); }
            if (bhChanged) OnMhChange?.Invoke();
            NotifyChange();
            return;
        }

        // Resolve the own callsign for this node
        var myCallsign = _nodeManager?.GetCallsignForNode(nodeId) ?? _settings.MyCallsign;

        // Match a Pong reply to a pending outgoing ping and compute the round-trip time.
        if (!message.IsBroadcast && !string.IsNullOrEmpty(message.From)
            && message.Text.TrimStart().StartsWith("Pong!", StringComparison.OrdinalIgnoreCase))
        {
            var pingKey = PendingPingKey(ResolveBucketId(nodeId), message.From);
            if (_pendingPings.TryRemove(pingKey, out var pingMsg))
            {
                var rtt = message.Timestamp - pingMsg.Timestamp;
                if (rtt >= TimeSpan.Zero && rtt <= PingTimeout)
                {
                    message.PingRoundTrip = rtt;
                    // Copy over the ACK round-trip already measured on the outgoing ping, if it
                    // arrived first (the usual case – the ACK is a fast protocol ack, the Pong is
                    // an app-level reply that needs the partner's bot to process and send it).
                    message.PingAckRoundTrip = pingMsg.AckRoundTrip;
                }
            }
        }

        // Determine tab key based on destination:
        //   Broadcast from known correspondent     → sender's direct tab
        //   Broadcast from unknown station         → tab "*" ("Alle")
        //   Direct to us                           → tab by sender callsign
        //   Group (any other dst)                  → tab "#<group>"
        //
        // "Direct to us" means message.To matches our configured callsign (myCallsign)
        // OR the node is identified AND message.To looks like a callsign addressed to this node.
        //
        // Guard: MeshCom sends group numbers as bare digits (e.g. "26299") without '#'.
        // These must NOT be treated as direct messages. A real callsign always contains letters.
        // Additionally only treat as direct-to-node when To matches this node's hardware callsign
        // (i.e. the callsign the node actually uses on-air, which may differ from NodeProfile.Callsign).
        string tabKey;
        bool looksLikeCallsign = !string.IsNullOrEmpty(message.To)
            && message.To != "*"
            && !message.To.StartsWith('#')
            && message.To.Any(char.IsLetter);   // groups are purely numeric → no letters

        // Only flag as "direct to this node" when the destination callsign matches
        // the node's configured callsign.
        // Do NOT fall back to _settings.MyCallsign here – in multi-node setups that would
        // cause messages addressed to the primary node's callsign to open a direct tab on
        // every other node as well (e.g. a message to DH1FR-2 appearing on DH1FR-99).
        bool isDirectToNode = nodeId is not null
            && looksLikeCallsign
            && string.Equals(message.To, myCallsign, StringComparison.OrdinalIgnoreCase);

        if (message.IsBroadcast)
        {
            bool addressedToUs = string.Equals(message.To, myCallsign, StringComparison.OrdinalIgnoreCase);
            tabKey = addressedToUs && !string.IsNullOrEmpty(message.From) && state.Tabs.ContainsKey(message.From)
                ? message.From
                : "*";
        }
        else if (string.Equals(message.To, myCallsign, StringComparison.OrdinalIgnoreCase) || isDirectToNode)
        {
            // Direct message to this node (regardless of whether NodeProfile.Callsign matches exactly)
            // Guard: From can be null/empty for malformed packets – fall back to "*" (Alle) tab
            tabKey = !string.IsNullOrEmpty(message.From) ? message.From : "*";
        }
        else
        {
            // Guard: To can be null for malformed packets – fall back to "*" (Alle) tab
            tabKey = !string.IsNullOrEmpty(message.To) ? "#" + message.To : "*";
        }

        // For group messages, only auto-create a tab if the filter is disabled or the group is whitelisted.
        bool isGroup = tabKey.StartsWith('#');
        bool tabAllowed = !isGroup
            || !_settings.GroupFilterEnabled
            || _settings.Groups.Contains(tabKey, StringComparer.OrdinalIgnoreCase);

        // A direct message addressed to someone else (a sibling node's callsign or any third
        // station heard on the mesh/RF, e.g. To=DL6WAB) falls into the group branch above and
        // would open a pseudo-group tab "#DL6WAB" here. Group numbers are purely numeric, so a
        // callsign-like destination is never a group. Suppress the tab – the message still
        // appears in this node's monitor.
        if (isGroup && looksLikeCallsign)
            tabAllowed = false;

        // MH-Liste und Karte werden ausschließlich vom Primary-Node befüllt.
        var primaryState = GetPrimaryState();
        bool mhChanged = IsPrimaryNode(nodeId) && UpdateMhList(message, primaryState);

        ChatTab? tab = null;
        bool wasNewDirect = false;
        if (tabAllowed)
            tab = GetOrCreateTab(state, tabKey, nodeId, out wasNewDirect);

        // Somebody addressed us in a group ("@DH1FR-4 …"): decided only now, as the message arrives, so old
        // messages and the history loaded at start never count.
        bool mentionsUs = tab != null && (isGroup || tabKey == "*") && IsMentionOfUs(message);
        lock (_lock)
        {
            AppendToMonitor(message, state);
            if (tab != null)
            {
                if (mentionsUs) { message.MentionedUs = true; tab.MentionUnread++; }
                AppendToTab(tab, message);
                tab.UnreadCount++;
            }
        }

        if (wasNewDirect)
            OnNewDirectTab?.Invoke(message.From, message);

        bool isDirectToUs = !message.IsBroadcast &&
            !message.IsAck && !message.IsPositionBeacon && !message.IsTelemetry &&
            (string.Equals(message.To, myCallsign, StringComparison.OrdinalIgnoreCase) || isDirectToNode);
        // Unread alert bookkeeping must happen before NotifyChange(): a viewer that is really looking
        // clears it again while handling that change, so only unseen messages survive to the timer.
        if (isDirectToUs && tab != null && tabKey != "*" && !tabKey.StartsWith('#')
            && !MeshcomWebDesk.Services.Bot.BotCommandService.IsCommand(message.Text))
            RegisterUnreadDirect(tab, message, nodeId);

        if (isDirectToUs && !wasNewDirect)
            OnDirectMessage?.Invoke(message.From, message);

        if (wasNewDirect && tab != null)
            _ = CheckQsoSummaryAsync(tab, tabKey);

        if (mhChanged) OnMhChange?.Invoke();
        NotifyChange();

        // One-time side effects: fire only for the first copy across all nodes, otherwise a
        // message heard by two nodes would trigger duplicate webhooks/notifications.
        // OnBotCommand/OnDirectMessage below need no gate – their To==myCallsign check already
        // limits them to the one node the message was addressed to.
        if (isFirstReceipt)
        {
            _ = _webhook.SendAsync(message, "message");
            _ = _mqtt?.PublishAsync(message, "message");
            CheckWatchlist(message);
            CheckWatchGroups(message, tabKey, myCallsign);
            CheckCq(message, tabKey, myCallsign);

            if (mentionsUs && _settings.MentionAlertEnabled)
            {
                _logger.LogInformation("Mention of our callsign: From={From} Tab={Tab}", message.From, tabKey);
                OnMentionHit?.Invoke(tabKey, message.From, message);
            }
        }

        if (!message.IsBroadcast &&
            string.Equals(message.To, myCallsign, StringComparison.OrdinalIgnoreCase) &&
            MeshcomWebDesk.Services.Bot.BotCommandService.IsCommand(message.Text))
            OnBotCommand?.Invoke(message);
    }

    /// <summary>Add an outgoing message to the correct tab.</summary>
    public void AddOutgoingMessage(MeshcomMessage message) => AddOutgoingMessage(message, message.NodeId);

    public void AddOutgoingMessage(MeshcomMessage message, Guid? nodeId)
    {
        var state = ResolveState(nodeId);
        var tabKey = message.IsBroadcast ? "*" : message.To;
        var tab = GetOrCreateTab(state, tabKey, nodeId);

        // Track direct pings so the round-trip time can be shown on the partner's Pong reply.
        if (!message.IsBroadcast && !message.To.StartsWith('#') && IsPingText(message.Text))
            _pendingPings[PendingPingKey(ResolveBucketId(nodeId), message.To)] = message;

        lock (_lock)
        {
            AppendToMonitor(message, state);
            AppendToTab(tab, message);
        }
        NotifyChange();
    }

    /// <summary>Add a message to the raw feed only, without routing it to any tab.</summary>
    public void AddRawMessage(MeshcomMessage message) => AddRawMessage(message, message.NodeId);

    public void AddRawMessage(MeshcomMessage message, Guid? nodeId)
    {
        lock (_lock) { AppendToMonitor(message, ResolveState(nodeId)); }
        NotifyChange();
    }

    /// <summary>
    /// Network time-sync broadcast ("{CET}2026-…"): monitor only, no tab. Goes through the same duplicate check
    /// as chat messages – the packet reaches us twice when KISS and ext-udp both deliver it (or the mesh does),
    /// and would otherwise show up twice in the monitor.
    /// </summary>
    public void AddTimeSync(MeshcomMessage message)
    {
        if (IsDuplicate(message, ResolveBucketId(message.NodeId), out _))
        {
            _logger.LogDebug("Duplicate time-sync suppressed: From={From} Text={Text}", message.From, message.Text);
            return;
        }
        AddRawMessage(message);
    }

    /// <summary>Open a new tab manually.</summary>
    public ChatTab OpenTab(string key) => OpenTab(key, null);

    public ChatTab OpenTab(string key, Guid? nodeId)
    {
        var state = ResolveState(nodeId);
        var tab = GetOrCreateTab(state, key, nodeId);
        state.ActiveTabKey = key;
        // Backward-compat: keep legacy ActiveTabKey in sync when operating on primary node
        if (nodeId is null || nodeId == Guid.Empty) ActiveTabKey = key;
        NotifyChange();
        if (key != "*" && !key.StartsWith('#'))
            _ = CheckQsoSummaryAsync(tab, key);
        return tab;
    }

    /// <summary>
    /// Public entry point so the UI can trigger a QSO summary check
    /// when a tab is selected that has no icon yet.
    /// Guards against duplicate concurrent checks via <see cref="ChatTab.QsoSummaryCheckPending"/>.
    /// </summary>
    public void TriggerQsoSummaryCheck(ChatTab tab, string callsign)
    {
        if (tab.QsoSummaryCheckPending) return;
        tab.QsoSummaryCheckPending = true;
        _ = CheckQsoSummaryAsync(tab, callsign);
    }

    /// <summary>Checks whether a QSO summary exists and sets the flag on the tab.</summary>
    private async Task CheckQsoSummaryAsync(ChatTab tab, string callsign)
    {
        try
        {
            var callsignBase = callsign.Contains('-') ? callsign[..callsign.IndexOf('-')] : callsign;
            tab.QsoSummaryCallsignBase = callsignBase;
            _logger.LogInformation("ChatService: CheckQsoSummaryAsync tab={Tab} callsignBase={Base}", callsign, callsignBase);
            tab.HasQsoSummary = await _qsoSummary.HasSummaryAsync(callsignBase);
            _logger.LogInformation("ChatService: CheckQsoSummaryAsync tab={Tab} → HasQsoSummary={Result}", callsign, tab.HasQsoSummary);
            if (tab.HasQsoSummary)
                NotifyChange();
        }
        finally
        {
            tab.QsoSummaryCheckPending = false;
        }
    }

    /// <summary>Close a tab.</summary>
    public void CloseTab(string key) => CloseTab(key, null);

    public void CloseTab(string key, Guid? nodeId)
    {
        ResolveState(nodeId).Tabs.TryRemove(key, out _);
        NotifyChange();
    }

    /// <summary>Resets the unread counter for the given tab.</summary>
    public void ClearUnread(string key) => ClearUnread(key, null);

    public void ClearUnread(string key, Guid? nodeId)
    {
        if (ResolveState(nodeId).Tabs.TryGetValue(key, out var tab))
            lock (_lock) { tab.UnreadCount = 0; tab.MentionUnread = 0; }
    }

    // ── Mentions of our own callsign ──────────────────────────────────────

    /// <summary>All callsigns we answer to: the configured one and the callsign of every enabled node.</summary>
    public List<string> GetOwnCallsigns()
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrWhiteSpace(_settings.MyCallsign)) set.Add(_settings.MyCallsign.Trim());
        if (_nodeManager is not null)
            foreach (var n in _nodeManager.Nodes)
            {
                var c = n.IsPrimary ? _settings.MyCallsign : n.Callsign;
                if (!string.IsNullOrWhiteSpace(c)) set.Add(c.Trim());
            }
        return set.ToList();
    }

    /// <summary>
    /// An incoming message from somebody else that carries "@<own callsign>" (see <see cref="MentionHelper"/>).
    /// Acks, positions and telemetry are never mentions.
    /// </summary>
    private bool IsMentionOfUs(MeshcomMessage message)
    {
        if (message.IsOutgoing || message.IsAck || message.IsPositionBeacon || message.IsTelemetry) return false;
        if (string.IsNullOrEmpty(message.Text) || message.Text.IndexOf('@') < 0) return false;
        var own = GetOwnCallsigns();
        if (own.Contains(message.From, StringComparer.OrdinalIgnoreCase)) return false;   // an echo of our own message
        return MentionHelper.MentionsAny(message.Text, own);
    }

    /// <summary>
    /// Removes the mention marks from the messages of a tab. Called when the user leaves the tab: while reading it
    /// the new mentions stand out, afterwards they are ordinary messages again.
    /// </summary>
    public void ClearMentionMarks(Guid? nodeId, string key)
    {
        if (!ResolveState(nodeId).Tabs.TryGetValue(key, out var tab)) return;
        lock (_lock)
        {
            foreach (var m in tab.Messages)
                if (m.MentionedUs) m.MentionedUs = false;
        }
    }

    // ── Unread tracking / MQTT unread alert ───────────────────────────────

    /// <summary>
    /// Pending unread-alert timers, keyed "{bucketId}:{tabKey}". One timer per conversation:
    /// several messages arriving while it runs are reported together as a single alert.
    /// </summary>
    private readonly ConcurrentDictionary<string, byte> _alertTimers = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Total unread messages in the direct (1:1) tabs of a node – group and broadcast tabs are not counted.
    /// Shown as a badge on the node switcher.
    /// </summary>
    public int GetUnreadDirectCount(Guid? nodeId)
    {
        lock (_lock)
        {
            return ResolveState(nodeId).Tabs.Values
                .Where(t => t.Key != "*" && !t.Key.StartsWith('#'))
                .Sum(t => t.UnreadCount);
        }
    }

    /// <summary>
    /// Total unread messages over all tabs of all nodes that exist right now (direct, group and "All"). Tabs are only
    /// cleared while somebody really looks at them, so this is what is still waiting – shown in the browser tab title.
    /// Only the state of the configured nodes counts: a bucket left over from a deleted or re-created node profile has
    /// no tab on screen, so its unread messages could never be looked at and the number would never drop to 0.
    /// </summary>
    public int GetUnreadTotal()
    {
        var states = CurrentNodeStates();
        lock (_lock)
        {
            return states.Sum(st => st.Tabs.Values.Sum(t => t.UnreadCount));
        }
    }

    /// <summary>
    /// The part of <see cref="GetUnreadTotal"/> that is addressed to us: unread messages in direct (1:1) tabs plus unread
    /// mentions of our callsign in group / "All" tabs. Shown as the badge on the installed app's icon.
    /// </summary>
    public int GetUnreadImportantTotal()
    {
        var states = CurrentNodeStates();
        lock (_lock)
        {
            return states.Sum(st => st.Tabs.Values.Sum(t =>
                t.Key == "*" || t.Key.StartsWith('#') ? t.MentionUnread : t.UnreadCount));
        }
    }

    private List<NodeState> CurrentNodeStates()
    {
        var ids = _nodeManager?.Nodes.Select(n => (Guid?)n.Id).ToList() ?? [];
        if (ids.Count == 0) ids.Add(null);   // legacy single-node mode
        return ids.Select(ResolveState).Distinct().ToList();
    }

    /// <summary>
    /// Marks a tab as actually seen by a person: resets the unread counter and the alert state.
    /// If an unread alert had already been published, a matching "read" message is published.
    /// </summary>
    /// <param name="notify">False when called from a UI refresh handler (avoids refresh loops).</param>
    public void MarkAttended(Guid? nodeId, string key, bool notify = true)
    {
        if (!ResolveState(nodeId).Tabs.TryGetValue(key, out var tab)) return;

        bool changed, sendRead;
        lock (_lock)
        {
            changed  = tab.UnreadCount != 0 || tab.MentionUnread != 0 || tab.AlertUnread != 0 || tab.AlertPublished;
            sendRead = tab.AlertPublished;
            tab.UnreadCount      = 0;
            tab.MentionUnread    = 0;
            tab.AlertUnread      = 0;
            tab.AlertLastMessage = null;
            tab.AlertPublished   = false;
        }

        if (sendRead)
            _ = _mqtt?.PublishReadAsync(OwnCallsign(nodeId), key);
        if (changed && notify)
            NotifyChange();
    }

    private string OwnCallsign(Guid? nodeId) => _nodeManager?.GetCallsignForNode(nodeId) ?? _settings.MyCallsign;

    private void RegisterUnreadDirect(ChatTab tab, MeshcomMessage message, Guid? nodeId)
    {
        lock (_lock)
        {
            tab.AlertUnread++;
            tab.AlertLastMessage = message;
        }

        var cfg = _settings.Mqtt;
        if (!cfg.Enabled || !cfg.UnreadAlertEnabled || _mqtt is null) return;

        var timerKey = $"{ResolveBucketId(nodeId)}:{tab.Key}";
        if (!_alertTimers.TryAdd(timerKey, 0)) return;

        var delay = TimeSpan.FromSeconds(Math.Clamp(cfg.UnreadAlertSeconds, 5, 3600));
        var key   = tab.Key;
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(delay);
                // Release the slot first so a message arriving while we publish starts a new cycle.
                _alertTimers.TryRemove(timerKey, out _);
                FireUnreadAlert(nodeId, key);
            }
            catch (Exception ex)
            {
                _alertTimers.TryRemove(timerKey, out _);
                _logger.LogError(ex, "Unread alert failed for {Tab}", key);
            }
        });
    }

    private void FireUnreadAlert(Guid? nodeId, string key)
    {
        if (!ResolveState(nodeId).Tabs.TryGetValue(key, out var tab)) return;

        // Last resort: somebody is looking at this very tab right now.
        var bucket = ResolveBucketId(nodeId);
        if (_attention.IsAnyoneAttending((n, k) =>
                ResolveBucketId(n) == bucket && string.Equals(k, key, StringComparison.OrdinalIgnoreCase)))
        {
            MarkAttended(nodeId, key);
            return;
        }

        int count;
        MeshcomMessage? last;
        lock (_lock)
        {
            if (tab.AlertUnread <= 0) return;
            count = tab.AlertUnread;
            last  = tab.AlertLastMessage;
            tab.AlertPublished = true;
        }

        _ = _mqtt?.PublishUnreadAsync(OwnCallsign(nodeId), key, count, last);
    }

    /// <summary>
    /// Assigns the node sequence number (from the echo packet) to the most recent
    /// outgoing message sent to <paramref name="destination"/> that has no sequence yet.
    /// </summary>
    public void AssignOutgoingSequence(string destination, string? sequenceNumber) =>
        AssignOutgoingSequence(destination, sequenceNumber, null, null);

    public void AssignOutgoingSequence(string destination, string? sequenceNumber, Guid? nodeId) =>
        AssignOutgoingSequence(destination, sequenceNumber, nodeId, null);

    public void AssignOutgoingSequence(string destination, string? sequenceNumber, Guid? nodeId, string? viaPath, string? msgId = null)
    {
        bool Found(IEnumerable<MeshcomMessage> messages)
        {
            lock (_lock)
            {
                var msg = messages.LastOrDefault(m =>
                    m.IsOutgoing &&
                    (m.SequenceNumber == null || m.SequenceNumber == "TX") &&
                    string.Equals(m.To.TrimStart('#'), destination.TrimStart('#'), StringComparison.OrdinalIgnoreCase));
                if (msg == null) return false;
                // Group echoes have no {NNN} – preserve existing sequence number rather than overwriting with null
                if (sequenceNumber != null)
                    msg.SequenceNumber = sequenceNumber;
                msg.NodeEchoReceived = true;
                // The echo's msg_id is the key the node's JSON ack datagrams refer to (see AddNodeAck).
                if (!string.IsNullOrEmpty(msgId))
                    msg.MsgId = msgId;
                // The node echo is the first point where the actual via-routing becomes known
                if (viaPath != null)
                    msg.ViaPath = viaPath;
                return true;
            }
        }

        // Search the node whose echo arrived first, then fall back to all other nodes.
        // A relay echo (src_type:"lora", src=myCallsign) may arrive from a sibling node's
        // IP, so its nodeId key differs from the state bucket that holds the outgoing message.
        if (!Found(ResolveState(nodeId).Messages))
        {
            foreach (var state in _nodeState.Values)
                if (Found(state.Messages)) break;
        }

        NotifyChange();
    }

    /// <summary>
    /// Marks the outgoing message with the given sequence number as acknowledged
    /// after an APRS ACK packet has been received.
    /// <para>
    /// If no message with that exact sequence number is found (because the node never
    /// echoed back a <c>{NNN}</c> marker), falls back to matching the <em>oldest</em>
    /// unacknowledged outgoing message addressed to <paramref name="ackSender"/>.
    /// Uses FirstOrDefault (oldest first) so rapid multi-message sequences are matched
    /// in the correct order.
    /// </para>
    /// </summary>
    public void MarkMessageAcknowledged(string sequenceNumber, string? ackSender = null, bool isGateway = false) =>
        MarkMessageAcknowledged(sequenceNumber, null, ackSender, isGateway, DateTime.Now);

    public void MarkMessageAcknowledged(string sequenceNumber, Guid? nodeId, string? ackSender = null, bool isGateway = false, DateTime? ackTimestamp = null)
    {
        var ackedAt = ackTimestamp ?? DateTime.Now;

        bool Found(IEnumerable<MeshcomMessage> messages)
        {
            lock (_lock)
            {
                // Sequence numbers wrap at 999 and are reused (also across restarts), so several
                // outgoing messages can carry the same number. Prefer the newest still-unacknowledged
                // one addressed to the ACK sender, then the newest unacknowledged one, and only then
                // the newest already-acknowledged one (repeat ACK, e.g. gateway after LoRa).
                bool SeqMatch(MeshcomMessage m) => m.IsOutgoing && m.SequenceNumber == sequenceNumber;
                bool ToSender(MeshcomMessage m) => ackSender != null &&
                    string.Equals(m.To, ackSender, StringComparison.OrdinalIgnoreCase);
                var msg = messages.LastOrDefault(m => SeqMatch(m) && ToSender(m) && !m.IsAcknowledged)
                       ?? messages.LastOrDefault(m => SeqMatch(m) && !m.IsAcknowledged)
                       ?? messages.LastOrDefault(m => SeqMatch(m) && ToSender(m))
                       ?? messages.LastOrDefault(SeqMatch);

                if (msg == null && ackSender != null)
                {
                    var cutoff = DateTime.Now.AddMinutes(-10);
                    bool ToAckSender(MeshcomMessage m) =>
                        m.IsOutgoing && m.Timestamp >= cutoff &&
                        string.Equals(m.To, ackSender, StringComparison.OrdinalIgnoreCase);
                    // Oldest still-unacknowledged message first, so a burst of ACKs marches
                    // through the pending messages in order. Fall back to the newest already-
                    // acknowledged one only for a repeat ACK (e.g. gateway after LoRa).
                    msg = messages.FirstOrDefault(m => ToAckSender(m) && !m.IsAcknowledged)
                       ?? messages.LastOrDefault(ToAckSender);
                }

                if (msg != null)
                {
                    msg.SequenceNumber  = sequenceNumber;
                    msg.IsAcknowledged  = true;
                    // An ACK proves the node received and transmitted the message – clear warning triangle.
                    msg.NodeEchoReceived = true;
                    // Accumulate delivery flags – never clear a flag that was already set.
                    if (isGateway)  msg.IsGatewayDelivered = true;
                    else            msg.IsLoraDelivered    = true;
                    // Set once, on the first ACK – a later second ACK (e.g. gateway after LoRa) must not overwrite it.
                    var rtt = ackedAt - msg.Timestamp;
                    if (rtt >= TimeSpan.Zero)
                        msg.AckRoundTrip ??= rtt;
                    return true;
                }
                return false;
            }
        }

        // Search the node that received the ACK first, then fall back to all other nodes.
        // In multi-node setups the outgoing message may have been sent from a different node
        // than the one that received the ACK (e.g. DH1FR-99 sent Pong, DH1FR-2 ACKs it back
        // and the ACK arrives at DH1FR-2's WebDesk – but the Pong lives in DH1FR-99's state).
        bool acked = Found(ResolveState(nodeId).Messages);
        if (!acked)
        {
            foreach (var state in _nodeState.Values)
                if (Found(state.Messages)) { acked = true; break; }
        }

        _logger.LogDebug("MarkMessageAcknowledged: seq={Seq} ackSender={Sender} → {Result}",
            sequenceNumber, ackSender ?? "(none)", acked ? "matched" : "NO match");

        NotifyChange();
    }

    /// <summary>
    /// Processes an incoming APRS ACK: marks the matched outgoing message as delivered,
    /// updates the relay path and signal data for the sending station in the MH list
    /// (so the connection appears on the map), and appends the ACK to the monitor feed.
    /// </summary>
    public void AddAck(MeshcomMessage message) => AddAck(message, message.NodeId);

    public void AddAck(MeshcomMessage message, Guid? nodeId)
    {
        if (message.SequenceNumber != null)
        {
            var isGateway = string.Equals(message.SrcType, "udp", StringComparison.OrdinalIgnoreCase);
            MarkMessageAcknowledged(message.SequenceNumber, nodeId, message.From, isGateway, message.Timestamp);
        }
        var ackState = ResolveState(nodeId);
        bool ackMhChanged = IsPrimaryNode(nodeId) && UpdateMhList(message, GetPrimaryState());
        lock (_lock) { AppendToMonitor(message, ackState); }
        if (ackMhChanged) OnMhChange?.Invoke();
        NotifyChange();
        CheckWatchlist(message);
    }

    /// <summary>
    /// Applies the node's JSON delivery-status datagram (<c>{"type":"ack","msg_id":…,"status":…}</c>) to the
    /// outgoing message whose echo carried the same <c>msg_id</c>. Status: 0 = heard by a neighbour node
    /// (only confirms the node transmitted), 1 = gateway/server ACK, 2 = destination (peer) ACK,
    /// 3 = failed (retransmit ladder gave up), 4 = held by the store node named in <c>from</c>.
    /// Unknown msg_ids (e.g. a message sent from another client) are ignored.
    /// </summary>
    public void AddNodeAck(MeshcomMessage ack, Guid? nodeId)
    {
        if (string.IsNullOrEmpty(ack.MsgId) || ack.AckStatus is null) return;

        bool Apply(IEnumerable<MeshcomMessage> messages)
        {
            lock (_lock)
            {
                var msg = messages.LastOrDefault(m => m.IsOutgoing && !string.IsNullOrEmpty(m.MsgId) &&
                    string.Equals(m.MsgId, ack.MsgId, StringComparison.OrdinalIgnoreCase));
                if (msg == null) return false;

                msg.NodeEchoReceived = true;
                switch (ack.AckStatus)
                {
                    case 0: // heard by a neighbour – transmission confirmed, not yet delivered
                        break;
                    case 1:
                    case 2:
                        msg.IsAcknowledged = true;
                        msg.DeliveryFailed = false;
                        if (ack.AckStatus == 1) msg.IsGatewayDelivered = true;
                        else                    msg.IsLoraDelivered    = true;
                        var rtt = ack.Timestamp - msg.Timestamp;
                        if (rtt >= TimeSpan.Zero) msg.AckRoundTrip ??= rtt;
                        break;
                    case 3:
                        if (!msg.IsAcknowledged) msg.DeliveryFailed = true;
                        break;
                    case 4:
                        if (!msg.IsAcknowledged && !string.IsNullOrEmpty(ack.From)) msg.HeldBy = ack.From;
                        break;
                }
                return true;
            }
        }

        bool matched = Apply(ResolveState(nodeId).Messages);
        if (!matched)
            foreach (var state in _nodeState.Values)
                if (Apply(state.Messages)) { matched = true; break; }

        _logger.LogDebug("AddNodeAck: msg_id={MsgId} status={Status} from={From} → {Result}",
            ack.MsgId, ack.AckStatus, ack.From, matched ? "matched" : "no match");
        if (matched) NotifyChange();
    }

    /// <summary>
    /// Processes a store-and-forward custody notice (":sto&lt;NNN&gt;"): the sending mailbox node holds our DM,
    /// so the matching outgoing message is flagged <see cref="MeshcomMessage.HeldBy"/> (not acknowledged –
    /// the real ACK follows once the target collects it) and the notice is appended to the monitor.
    /// </summary>
    public void AddHoldNotice(MeshcomMessage message) => AddHoldNotice(message, message.NodeId);

    public void AddHoldNotice(MeshcomMessage message, Guid? nodeId)
    {
        var state = ResolveState(nodeId);
        lock (_lock)
        {
            // Same newest-unacknowledged preference as for ACKs (sequence numbers wrap and get reused);
            // the DM may live in another node's state than the one that heard the notice.
            bool Held(MeshcomMessage m) => m.IsOutgoing && !m.IsAcknowledged && m.SequenceNumber == message.SequenceNumber;
            var msg = state.Messages.LastOrDefault(Held)
                   ?? _nodeState.Values.SelectMany(s => s.Messages).LastOrDefault(Held);
            if (msg != null) msg.HeldBy = message.From;
            AppendToMonitor(message, state);
        }
        NotifyChange();
    }

    /// <summary>
    /// Copies role / bidirectional-neighbour / gateway data from a parsed <c>--mheard</c> answer
    /// (firmware 4.40a, see <see cref="MhParser"/>) onto the matching MH-list stations of the node
    /// whose console was queried. Stations not heard via ext-udp are skipped (nothing to attach to).
    /// </summary>
    public void ApplyMheardInfo(IEnumerable<MhEntry> entries, Guid? nodeId)
    {
        var state = ResolveState(nodeId);
        bool changed = false;
        foreach (var e in entries)
        {
            if (e.Role == "" || !state.MhList.TryGetValue(e.Call, out var s)) continue;
            bool gw = e.Gw.Equals("Y", StringComparison.OrdinalIgnoreCase);
            int? nb = int.TryParse(e.Nb, out var n) ? n : null;
            if (s.NodeRole != e.Role || s.BidirNeighbours != nb || s.MhGateway != gw) changed = true;
            s.NodeRole = e.Role; s.BidirNeighbours = nb; s.MhGateway = gw;
        }
        if (changed && IsPrimaryNode(nodeId)) OnMhChange?.Invoke();
    }

    /// <summary>Remove all entries from the MH list (primary node only).</summary>
    public void ClearMhList()
    {
        foreach (var state in _nodeState.Values)
            state.MhList.Clear();
        OnMhChange?.Invoke();
        OnChange?.Invoke();
    }

    /// <summary>
    /// Removes MH list entries whose <c>LastHeard</c> timestamp is older than
    /// <see cref="MeshcomSettings.MhMaxAgeHours"/> hours.
    /// Does nothing when <c>MhMaxAgeHours</c> is 0 (feature disabled).
    /// </summary>
    /// <returns>Number of removed entries.</returns>
    public int PurgeMhListByAge()
    {
        int maxAgeHours = _settings.MhMaxAgeHours;
        if (maxAgeHours <= 0) return 0;

        var cutoff = DateTime.Now.AddHours(-maxAgeHours);
        int total = 0;
        foreach (var state in _nodeState.Values)
        {
            var toRemove = state.MhList.Where(kv => kv.Value.LastHeard < cutoff).Select(kv => kv.Key).ToList();
            foreach (var key in toRemove) state.MhList.TryRemove(key, out _);
            total += toRemove.Count;
        }

        if (total > 0) { OnMhChange?.Invoke(); OnChange?.Invoke(); }
        return total;
    }

    public void RemoveFromMhList(string callsign)
    {
        foreach (var state in _nodeState.Values)
            state.MhList.TryRemove(callsign, out _);
        OnMhChange?.Invoke();
        OnChange?.Invoke();
    }

    /// <summary>Clears all chat tabs, MH list and monitor entries across all nodes.</summary>
    public void ClearAllData()
    {
        lock (_lock)
        {
            foreach (var state in _nodeState.Values)
            {
                state.Tabs.Clear();
                state.MhList.Clear();
                state.Messages.Clear();
            }
            _seenMessageKeys.Clear();
        }
        NotifyChange();
    }

    /// <summary>Creates a thread-safe snapshot of all node states.</summary>
    public PersistenceSnapshot CreateSnapshot()
    {
        var primaryState = GetPrimaryState();
        lock (_lock)
        {
            // Build the legacy primary-node fields (backwards compat)
            var snapshot = new PersistenceSnapshot
            {
                SavedAt         = DateTime.Now,
                Tabs            = primaryState.Tabs.Values
                                    .Select(t => new ChatTab { NodeId = t.NodeId, Key = t.Key, Title = t.Title, Messages = t.Messages.ToList(), SavedUnread = t.UnreadCount, SavedMentionUnread = t.MentionUnread })
                                    .ToList(),
                MhList          = primaryState.MhList.Values.ToList(),
                MonitorMessages = primaryState.Messages.ToList(),
                TabOrder        = primaryState.TabOrder.ToList()
            };

            // Persist every known node state into NodeSnapshots
            foreach (var (nodeId, state) in _nodeState)
            {
                snapshot.NodeSnapshots[nodeId.ToString()] = new NodeSnapshotEntry
                {
                    Tabs            = state.Tabs.Values
                                        .Select(t => new ChatTab { NodeId = t.NodeId, Key = t.Key, Title = t.Title, Messages = t.Messages.ToList(), SavedUnread = t.UnreadCount, SavedMentionUnread = t.MentionUnread })
                                        .ToList(),
                    MonitorMessages = state.Messages.ToList(),
                    TabOrder        = state.TabOrder.ToList()
                };
            }

            return snapshot;
        }
    }

    /// <summary>Restores state from a previously saved snapshot into all node states.</summary>
    public void LoadSnapshot(PersistenceSnapshot snapshot)
    {
        lock (_lock)
        {
            // ── Restore per-node data from NodeSnapshots (multi-node format) ──
            foreach (var (nodeIdStr, entry) in snapshot.NodeSnapshots)
            {
                if (!Guid.TryParse(nodeIdStr, out var nodeId)) continue;
                var state = _nodeState.GetOrAdd(nodeId, _ => new NodeState());

                state.Messages.Clear();
                state.Messages.AddRange(entry.MonitorMessages.TakeLast(_settings.MonitorMaxMessages));

                state.Tabs.Clear();
                foreach (var tab in entry.Tabs)
                {
                    if (string.IsNullOrEmpty(tab.Key)) continue;
                    bool isGroup   = tab.Key.StartsWith('#');
                    bool tabAllowed = !isGroup
                        || !_settings.GroupFilterEnabled
                        || _settings.Groups.Contains(tab.Key, StringComparer.OrdinalIgnoreCase);
                    if (tabAllowed)
                    {
                        var max = _settings.TabMaxMessages;
                        if (max > 0 && tab.Messages.Count > max)
                            tab.Messages.RemoveRange(0, tab.Messages.Count - max);
                        tab.MessageCount = tab.Messages.Count;
                        tab.UnreadCount  = Math.Min(tab.SavedUnread, tab.Messages.Count);
                        tab.MentionUnread = Math.Min(tab.SavedMentionUnread, tab.UnreadCount);
                        state.Tabs[tab.Key] = tab;
                    }
                }

                state.TabOrder = entry.TabOrder.Count > 0 ? [.. entry.TabOrder] : [];
            }

            // ── Restore MH list + primary fallback (legacy single-node snapshots) ──
            var primaryState = GetPrimaryState();

            // MH list is always primary-only
            primaryState.MhList.Clear();
            foreach (var station in snapshot.MhList)
            {
                // Snapshots from before RelayPathHistory existed only carry LastRelayPath;
                // seed the history from it so relay lines appear right after restart.
                if (station.RelayPathHistory.Count == 0 && !string.IsNullOrEmpty(station.LastRelayPath))
                {
                    station.RelayPathHistory.Add(new RelayPathStat
                    {
                        Path     = station.LastRelayPath,
                        Count    = Math.Max(station.RelayPathCount, 1),
                        LastSeen = station.LastHeard
                    });
                }
                primaryState.MhList[station.Callsign] = station;
            }

            // If the new NodeSnapshots dict was empty (old snapshot file), fall back to
            // restoring the legacy Tabs/MonitorMessages into the primary state
            if (snapshot.NodeSnapshots.Count == 0)
            {
                primaryState.Messages.Clear();
                primaryState.Messages.AddRange(snapshot.MonitorMessages.TakeLast(_settings.MonitorMaxMessages));

                primaryState.Tabs.Clear();
                foreach (var tab in snapshot.Tabs)
                {
                    if (string.IsNullOrEmpty(tab.Key)) continue;
                    bool isGroup   = tab.Key.StartsWith('#');
                    bool tabAllowed = !isGroup
                        || !_settings.GroupFilterEnabled
                        || _settings.Groups.Contains(tab.Key, StringComparer.OrdinalIgnoreCase);
                    if (tabAllowed)
                    {
                        var max = _settings.TabMaxMessages;
                        if (max > 0 && tab.Messages.Count > max)
                            tab.Messages.RemoveRange(0, tab.Messages.Count - max);
                        tab.MessageCount = tab.Messages.Count;
                        tab.UnreadCount  = Math.Min(tab.SavedUnread, tab.Messages.Count);
                        tab.MentionUnread = Math.Min(tab.SavedMentionUnread, tab.UnreadCount);
                        primaryState.Tabs[tab.Key] = tab;
                    }
                }

                primaryState.TabOrder = snapshot.TabOrder.Count > 0 ? [.. snapshot.TabOrder] : [];
            }
        }

        NotifyChange();
        PurgeMhListByAge();

        // Trigger QSO summary for all direct-message tabs across every node
        foreach (var (_, state) in _nodeState)
        {
            foreach (var tab in state.Tabs.Values.Where(t => t.Key != "*" && !t.Key.StartsWith('#')))
                _ = CheckQsoSummaryAsync(tab, tab.Key);
        }
    }

    /// <summary>
    /// Process a pure position beacon: update MH position data and add to raw feed.
    /// Does NOT open or update any chat tab.
    /// </summary>
    public void AddPositionBeacon(MeshcomMessage message) => AddPositionBeacon(message, message.NodeId);

    public void AddPositionBeacon(MeshcomMessage message, Guid? nodeId)
    {
        var state = ResolveState(nodeId);
        bool posMhChanged = IsPrimaryNode(nodeId) && UpdateMhList(message, GetPrimaryState());
        lock (_lock) { AppendToMonitor(message, state); }
        if (posMhChanged) OnMhChange?.Invoke();
        NotifyChange();
        _ = _webhook.SendAsync(message, "position");
        _ = _mqtt?.PublishAsync(message, "position");
        CheckWatchlist(message);
    }

    /// <summary>
    /// Process a telemetry packet
    /// Does NOT open or update any chat tab.
    /// </summary>
    public void AddTelemetry(MeshcomMessage message) => AddTelemetry(message, message.NodeId);

    public void AddTelemetry(MeshcomMessage message, Guid? nodeId)
    {
        var state = ResolveState(nodeId);
        bool telMhChanged = IsPrimaryNode(nodeId) && UpdateMhList(message, GetPrimaryState());
        lock (_lock) { AppendToMonitor(message, state); }
        if (telMhChanged) OnMhChange?.Invoke();
        NotifyChange();
        _ = _webhook.SendAsync(message, "telemetry");
        _ = _mqtt?.PublishAsync(message, "telemetry");
        CheckWatchlist(message);
    }

    /// <summary>Get a specific tab.</summary>
    public ChatTab? GetTab(string key) => GetTab(key, null);

    public ChatTab? GetTab(string key, Guid? nodeId)
    {
        ResolveState(nodeId).Tabs.TryGetValue(key, out var tab);
        return tab;
    }

    /// <summary>
    /// Returns the group label entry for a group number or tab key.
    /// Accepts both "#262" (tab key) and "262" (raw wire value) formats.
    /// Returns null if no label is configured for that group.
    /// </summary>
    public GroupLabelEntry? GetGroupLabel(string tabKey)
    {
        var number = tabKey.TrimStart('#');
        if (string.IsNullOrEmpty(number)) return null;
        return _settings.GroupLabels.FirstOrDefault(g =>
            string.Equals(g.Group, number, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Get a thread-safe snapshot of a tab's messages.</summary>
    public IReadOnlyList<MeshcomMessage> GetTabMessages(string key) => GetTabMessages(key, null);

    public IReadOnlyList<MeshcomMessage> GetTabMessages(string key, Guid? nodeId)
    {
        if (string.IsNullOrEmpty(key)) return [];
        if (!ResolveState(nodeId).Tabs.TryGetValue(key, out var tab))
            return [];
        lock (_lock) { return tab.Messages.ToList(); }
    }

    /// <summary>
    /// Returns true when this node's state bucket already stored an identical message within
    /// <see cref="DedupWindow"/>. Registers the message as seen on first encounter.
    /// Priority: msg_id (most reliable) → seq:{From}:{SeqNr} → txt:{From}:{To}:{Text}
    /// <para>
    /// Deduplication is scoped per state bucket (<paramref name="bucketId"/>): the same RF
    /// packet forwarded by two different nodes is stored once in <em>each</em> node's bucket,
    /// so every node processes its traffic independently. Repeated deliveries into the same
    /// bucket (mesh routing, node/lora double copies) are dropped as before.
    /// <paramref name="isFirstReceipt"/> is true only for the very first copy across all
    /// buckets – the caller uses it to fire global one-time side effects exactly once.
    /// </para>
    /// </summary>
    /// <summary>
    /// Firmware 4.35u+ re-sends an unacknowledged DM up to 3× and encodes the attempt in bits 10–11 of
    /// the 32-bit msg_id (<c>00</c> first send … <c>11</c> third retry). Clearing those bits maps every
    /// copy back to the original id so retries dedup like any other duplicate. Ids that are not
    /// 8 hex digits are returned unchanged.
    /// </summary>
    internal static string RetryNormalisedMsgId(string msgId) =>
        msgId.Length == 8 && uint.TryParse(msgId, System.Globalization.NumberStyles.HexNumber, null, out var id)
            ? (id & 0xFFFFF3FF).ToString("X8")
            : msgId;

    /// <summary>
    /// How long a copy registered WITHOUT msg_id still catches a later copy that carries one (the node and the
    /// LoRa copy of the same packet arrive within milliseconds; a person re-sending the text does not).
    /// </summary>
    private static readonly TimeSpan CrossFormatWindow = TimeSpan.FromSeconds(60);

    private bool IsDuplicate(MeshcomMessage message, Guid bucketId, out bool isFirstReceipt)
    {
        // A message that carries a msg_id is identified by that id alone: two messages with the same text but
        // different ids are two messages (a second ">ping", "73", "ok" ...). Text is only the fallback for copies
        // WITHOUT an id, and - briefly - for the same message arriving once with and once without an id.
        // ACKs keep the strict text rule (their text names the acknowledged message, retransmissions get new ids).
        var hasId      = !string.IsNullOrEmpty(message.MsgId);
        var strictText = !hasId || message.IsAck;

        // msg_id, seq number, and text are sender-assigned and identify the message globally;
        // the bucket prefix scopes storage deduplication to one node's state.
        string key = hasId
            ? $"mid:{RetryNormalisedMsgId(message.MsgId!)}"
            : !string.IsNullOrEmpty(message.SequenceNumber)
                ? $"seq:{message.From}:{message.SequenceNumber}"
                : $"txt:{message.From}:{message.To}:{message.Text}";

        var hasText = !string.IsNullOrEmpty(message.From) &&
                      !string.IsNullOrEmpty(message.To)   &&
                      !string.IsNullOrEmpty(message.Text);
        // "txt:" = registered by a message without msg_id (or an ACK), "txtid:" = registered by a message with one.
        string? txtKey   = hasText ? $"txt:{message.From}:{message.To}:{message.Text}"   : null;
        string? txtIdKey = hasText ? $"txtid:{message.From}:{message.To}:{message.Text}" : null;

        var bucketPrefix = bucketId.ToString("N");
        string B(string k) => $"{bucketPrefix}:{k}";

        lock (_lock)
        {
            var now    = DateTime.Now;
            var cutoff = now - DedupWindow;

            // Prune expired entries to keep the dictionary from growing unbounded
            var expired = _seenMessageKeys
                .Where(kv => kv.Value < cutoff)
                .Select(kv => kv.Key)
                .ToList();
            foreach (var k in expired)
                _seenMessageKeys.Remove(k);

            bool Seen(string k) => _seenMessageKeys.ContainsKey(k);
            bool SeenRecent(string k) => _seenMessageKeys.TryGetValue(k, out var t) && now - t < CrossFormatWindow;

            // Globally: has ANY node delivered this message already? (gates one-time side effects)
            isFirstReceipt = !Seen(key) &&
                             (txtKey == null ||
                              (strictText ? !Seen(txtKey) && !Seen(txtIdKey!) : !SeenRecent(txtKey)));

            // This node's bucket: stored already?
            if (Seen(B(key)))
                return true;
            if (txtKey != null)
            {
                if (strictText ? Seen(B(txtKey)) || Seen(B(txtIdKey!)) : SeenRecent(B(txtKey)))
                    return true;
            }

            _seenMessageKeys[key] = now;
            _seenMessageKeys[B(key)] = now;
            var textRegKey = strictText ? txtKey : txtIdKey;
            if (textRegKey != null && textRegKey != key)
            {
                _seenMessageKeys[textRegKey] = now;
                _seenMessageKeys[B(textRegKey)] = now;
            }
            return false;
        }
    }

    /// <summary>
    /// Updates the MH list from the given message.
    /// Returns <c>true</c> when the map/MH view should be refreshed:
    /// new station, position change, telemetry update, relay path change, or RSSI update.
    /// </summary>
    private bool UpdateMhList(MeshcomMessage message, NodeState state)
    {
        if (string.IsNullOrEmpty(message.From)) return false;
        RecordRelaySightings(message);
        try { OnPacketHeard?.Invoke(message); } catch { /* a faulty subscriber must not break packet handling */ }
        bool mhChanged = false;
        // Sensor values arrive as a tele packet (ext-UDP) or inside a position frame's comment (KISS: /T= /H= /P= /S=).
        bool carriesSensors = message.IsTelemetry ||
            (message.IsPositionBeacon && (message.Temp1.HasValue || message.Temp2.HasValue || message.Humidity.HasValue ||
                                          message.Pressure.HasValue || message.Uv.HasValue));
        state.MhList.AddOrUpdate(
            message.From,
            _ =>
            {
                mhChanged = true;
                var created = new HeardStation
                {
                    Callsign         = message.From,
                    FirstHeard       = message.Timestamp,
                    LastHeard        = message.Timestamp,
                    MessageCount     = (message.IsPositionBeacon || message.IsTelemetry || message.IsAck) ? 0 : 1,
                    LastDestination  = message.IsAck ? string.Empty : message.To,
                    LastMessage      = message.IsAck ? string.Empty : message.Text,
                    LastRssi         = message.Rssi,
                    LastSnr          = message.Snr,
                    Latitude         = message.Latitude,
                    Longitude        = message.Longitude,
                    Altitude         = message.Altitude,
                    LastPositionTime = message.Latitude.HasValue ? message.Timestamp : null,
                    Battery          = message.Battery,
                    NeighbourCount   = message.NeighbourCount,
                    AprsComment      = message.AprsComment,
                    HwId             = message.HwId,
                    Firmware         = message.Firmware,
                    LoraMod          = message.LoraMod,
                    MaxHop           = message.MaxHop,
                    AprsSymbol       = message.AprsSymbol,
                    AprsSymbolGroup  = message.AprsSymbolGroup,
                    LastRelayPath        = message.RelayPath,
                    HopCount             = message.RelayPath?.Split(',').Length - 1 ?? 0,
                    RelayPathCount       = message.RelayPath != null ? 1 : 0,
                    LastSrcType          = message.SrcType,
                    DirectLinkConfirmed  = (message.IsAck || (!message.IsPositionBeacon && !message.IsTelemetry))
                                           && message.RelayPath == null,
                    Temp1             = carriesSensors ? message.Temp1     : null,
                    Temp2             = carriesSensors ? message.Temp2     : null,
                    Humidity          = carriesSensors ? message.Humidity  : null,
                    Pressure          = carriesSensors ? message.Pressure  : null,
                    Uv                = carriesSensors ? message.Uv        : null,
                    LastTelemetryTime = carriesSensors ? message.Timestamp : null,
                };
                if (message.RelayPath is not null)
                    RecordRelayPath(created, message.RelayPath, message.Timestamp);
                return created;
            },
            (_, s) =>
            {
                s.LastHeard = message.Timestamp;
                if (!message.IsPositionBeacon && !message.IsTelemetry && !message.IsAck)
                {
                    s.MessageCount++;
                    s.LastDestination = message.To;
                    s.LastMessage     = message.Text;
                }
                if (message.Rssi.HasValue)    { s.LastRssi = message.Rssi;  mhChanged = true; }
                if (message.Snr.HasValue)     { s.LastSnr  = message.Snr;   mhChanged = true; }
                if (message.Battery.HasValue) { s.Battery  = message.Battery; mhChanged = true; }
                if (message.NeighbourCount.HasValue) { s.NeighbourCount = message.NeighbourCount; mhChanged = true; }
                if (!string.IsNullOrWhiteSpace(message.AprsComment)) { s.AprsComment = message.AprsComment; mhChanged = true; }
                if (message.HwId.HasValue)    s.HwId     = message.HwId;
                if (!string.IsNullOrEmpty(message.Firmware)) s.Firmware = message.Firmware;
                if (message.LoraMod.HasValue) s.LoraMod  = message.LoraMod;
                if (message.MaxHop.HasValue)  s.MaxHop   = message.MaxHop;
                if (!string.IsNullOrEmpty(message.AprsSymbol))
                {
                    s.AprsSymbol      = message.AprsSymbol;
                    s.AprsSymbolGroup = message.AprsSymbolGroup;
                }
                if (!string.IsNullOrEmpty(message.SrcType))  s.LastSrcType = message.SrcType;
                if ((message.IsAck || (!message.IsPositionBeacon && !message.IsTelemetry))
                    && message.RelayPath == null)
                    s.DirectLinkConfirmed = true;

                if (message.RelayPath is not null)
                {
                    var hops = message.RelayPath.Split(',').Length - 1;
                    s.HopCount = hops;
                    // Keep count when same path, reset when path changes
                    if (s.LastRelayPath == message.RelayPath)
                        s.RelayPathCount++;
                    else
                        s.RelayPathCount = 1;
                    s.LastRelayPath = message.RelayPath;
                    RecordRelayPath(s, message.RelayPath, message.Timestamp);
                    mhChanged = true;
                }
                else if (!string.Equals(message.SrcType, "udp", StringComparison.OrdinalIgnoreCase))
                {
                    // Heard directly over RF (no relay, not via a gateway/UDP bridge):
                    // the station is reachable directly *now*, so drop the stale routing.
                    // Without this, a previously seen relayed path stayed shown for ever.
                    if (s.HopCount != 0 || s.LastRelayPath is not null) mhChanged = true;
                    s.HopCount       = 0;
                    s.LastRelayPath  = null;
                    s.RelayPathCount = 0;
                    PruneStaleRelayPaths(s, message.Timestamp);
                }
                if (message.Latitude.HasValue)
                {
                    s.Latitude         = message.Latitude;
                    s.Longitude        = message.Longitude;
                    s.Altitude         = message.Altitude;
                    s.LastPositionTime = message.Timestamp;
                    mhChanged = true;
                }
                if (carriesSensors)
                {
                    if (message.Temp1.HasValue)    s.Temp1    = message.Temp1;
                    if (message.Temp2.HasValue)    s.Temp2    = message.Temp2;
                    if (message.Humidity.HasValue)  s.Humidity = message.Humidity;
                    if (message.Pressure.HasValue)  s.Pressure = message.Pressure;
                    if (message.Uv.HasValue)        s.Uv       = message.Uv;
                    s.LastTelemetryTime = message.Timestamp;
                    mhChanged = true;
                }
                return s;
            });

        return mhChanged;
    }

    /// <summary>
    /// Patches RSSI/SNR onto an already-recorded station and the last monitor row for it.
    /// Used by the KISS transport, where the signal values arrive in a separate RxMeta frame
    /// that is delivered just after the data frame has already been dispatched.
    /// </summary>
    public void ApplySignalMetadata(Guid? nodeId, string callsign, int? rssi, double? snr)
    {
        if (string.IsNullOrEmpty(callsign) || (rssi is null && snr is null)) return;

        bool mhChanged = false;
        lock (_lock)
        {
            if (IsPrimaryNode(nodeId) && GetPrimaryState().MhList.TryGetValue(callsign, out var st))
            {
                if (rssi.HasValue) st.LastRssi = rssi;
                if (snr.HasValue)  st.LastSnr  = snr;
                mhChanged = true;
            }
        }
        if (mhChanged) OnMhChange?.Invoke();
        NotifyChange();
    }

    /// <summary>
    /// Records a relay path observation in the station's bounded path history
    /// (least recently seen path is evicted when the cap is reached).
    /// </summary>
    private static void RecordRelayPath(HeardStation s, string path, DateTime timestamp)
    {
        lock (s.RelayPathHistory)
        {
            var stat = s.RelayPathHistory.FirstOrDefault(p => p.Path == path);
            if (stat is null)
            {
                if (s.RelayPathHistory.Count >= HeardStation.MaxRelayPathHistory)
                {
                    var oldest = s.RelayPathHistory.MinBy(p => p.LastSeen);
                    if (oldest is not null) s.RelayPathHistory.Remove(oldest);
                }
                stat = new RelayPathStat { Path = path };
                s.RelayPathHistory.Add(stat);
            }
            stat.Count++;
            stat.LastSeen = timestamp;
        }
    }

    /// <summary>Relay paths not seen for this long before a direct reception are considered superseded.</summary>
    private static readonly TimeSpan RelayPathSupersededAfter = TimeSpan.FromHours(1);

    /// <summary>
    /// Removes relay paths that were last seen long before a direct reception.
    /// Paths seen shortly before are kept, so a station that alternates between
    /// direct and relayed reception does not lose its map lines.
    /// </summary>
    private static void PruneStaleRelayPaths(HeardStation s, DateTime timestamp)
    {
        lock (s.RelayPathHistory)
            s.RelayPathHistory.RemoveAll(p => timestamp - p.LastSeen > RelayPathSupersededAfter);
    }

    private void AppendToMonitor(MeshcomMessage message, NodeState state)
    {
        state.Messages.Add(message);
        if (state.Messages.Count > _settings.MonitorMaxMessages)
            state.Messages.RemoveRange(0, state.Messages.Count - _settings.MonitorMaxMessages);
        _ = _sink.WriteAsync(message);
    }

    private void AppendToTab(ChatTab tab, MeshcomMessage message)
    {
        tab.Messages.Add(message);
        var max = _settings.TabMaxMessages;
        if (max > 0 && tab.Messages.Count > max)
            tab.Messages.RemoveRange(0, tab.Messages.Count - max);
        tab.MessageCount = tab.Messages.Count;
    }

    private ChatTab GetOrCreateTab(NodeState state, string key, Guid? nodeId, out bool wasNewDirect)
    {
        var newTab = new ChatTab
        {
            NodeId = nodeId,
            Key    = key,
            Title  = key switch { "*" => "Alle", _ => key }
        };
        var tab = state.Tabs.GetOrAdd(key, newTab);
        wasNewDirect = ReferenceEquals(tab, newTab) && key != "*" && !key.StartsWith('#');
        if (wasNewDirect) OnNewTab?.Invoke(key);
        return tab;
    }

    private ChatTab GetOrCreateTab(NodeState state, string key, Guid? nodeId) =>
        GetOrCreateTab(state, key, nodeId, out _);

    /// <summary>
    /// Checks <paramref name="message"/>.From against every entry in <see cref="MeshcomSettings.WatchCallsigns"/>.
    /// Fires <see cref="OnWatchlistHit"/> on the first match.
    /// </summary>
    private void CheckWatchlist(MeshcomMessage message)
    {
        if (string.IsNullOrEmpty(message.From)) return;
        var list = _settings.WatchCallsigns;
        if (list.Count == 0 || IsBlacklisted(message.From)) return;

        var typeLabel = message.IsAck ? "ACK" : message.IsPositionBeacon ? "POS" : message.IsTelemetry ? "TEL" : "MSG";
        _logger.LogDebug("Watchlist check: From={From} Type={Type} List=[{List}]",
            message.From, typeLabel, string.Join(",", list));

        if (message.IsAck            && !_settings.WatchOnAck)      { _logger.LogDebug("Watchlist: ACK filtered out"); return; }
        if (message.IsPositionBeacon && !_settings.WatchOnPosition)  { _logger.LogDebug("Watchlist: POS filtered out"); return; }
        if (message.IsTelemetry      && !_settings.WatchOnTelemetry) { _logger.LogDebug("Watchlist: TEL filtered out"); return; }
        if (!message.IsAck && !message.IsPositionBeacon && !message.IsTelemetry && !_settings.WatchOnMessage) { _logger.LogDebug("Watchlist: MSG filtered out"); return; }

        foreach (var entry in list)
        {
            if (string.IsNullOrWhiteSpace(entry)) continue;
            var matched = MatchesWatchEntry(message.From, entry.Trim());
            _logger.LogDebug("Watchlist: '{From}' vs '{Entry}' → {Match}", message.From, entry.Trim(), matched);
            if (matched)
            {
                _logger.LogInformation("Watchlist HIT: {From} ({Type})", message.From, typeLabel);
                OnWatchlistHit?.Invoke(message.From, message);
                return;
            }
        }
    }

    /// <summary>
    /// Fires <see cref="OnWatchGroupHit"/> for incoming text messages addressed to a group listed in
    /// <see cref="MeshcomSettings.WatchGroups"/>. Own messages are ignored.
    /// </summary>
    private void CheckWatchGroups(MeshcomMessage message, string tabKey, string myCallsign)
    {
        if (!tabKey.StartsWith('#')) return;
        if (message.IsAck || message.IsPositionBeacon || message.IsTelemetry) return;
        if (string.IsNullOrWhiteSpace(message.Text) || string.IsNullOrEmpty(message.From)) return;
        if (IsOwnCallsign(message.From, myCallsign)) return;

        var group = tabKey[1..];
        foreach (var entry in _settings.WatchGroups)
        {
            if (string.IsNullOrWhiteSpace(entry)) continue;
            if (string.Equals(entry.Trim().TrimStart('#'), group, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogInformation("Watchlist GROUP HIT: {Group} from {From}", group, message.From);
                OnWatchGroupHit?.Invoke(group, message.From, message);
                return;
            }
        }
    }

    /// <summary>
    /// True when <paramref name="callsign"/> belongs to the operator themself: same base callsign
    /// (any SSID) as <paramref name="myCallsign"/>, the configured MyCallsign, or any configured node.
    /// </summary>
    private bool IsOwnCallsign(string callsign, string myCallsign)
    {
        static string Base(string c) => c.Contains('-') ? c[..c.IndexOf('-')] : c;
        var cs = Base(callsign);
        if (!string.IsNullOrEmpty(myCallsign) && string.Equals(cs, Base(myCallsign), StringComparison.OrdinalIgnoreCase))
            return true;
        if (!string.IsNullOrEmpty(_settings.MyCallsign) && string.Equals(cs, Base(_settings.MyCallsign), StringComparison.OrdinalIgnoreCase))
            return true;
        return _nodeManager is not null && _nodeManager.Nodes.Any(n =>
            !string.IsNullOrEmpty(n.Callsign) && string.Equals(cs, Base(n.Callsign), StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Returns true when <paramref name="callsign"/> matches a watchlist <paramref name="entry"/>.
    /// Entry with SSID (contains '-') → exact match. Entry without SSID → base-callsign match.
    /// </summary>
    private static bool MatchesWatchEntry(string callsign, string entry)
    {
        if (entry.Contains('-'))
            return string.Equals(callsign, entry, StringComparison.OrdinalIgnoreCase);
        var baseCs = callsign.Contains('-') ? callsign[..callsign.IndexOf('-')] : callsign;
        return string.Equals(baseCs, entry, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// True when <paramref name="callsign"/> matches a blacklist entry. "DH1FR" and "DH1FR-*" match
    /// every SSID of that callsign; "DH1FR-55" matches only that exact callsign.
    /// </summary>
    private bool IsBlacklisted(string? callsign)
    {
        if (string.IsNullOrEmpty(callsign)) return false;
        foreach (var entry in _settings.BlacklistCallsigns)
        {
            if (string.IsNullOrWhiteSpace(entry)) continue;
            var e = entry.Trim();
            if (e.EndsWith("-*", StringComparison.Ordinal)) e = e[..^2];
            if (MatchesWatchEntry(callsign, e)) return true;
        }
        return false;
    }

    /// <summary>
    /// Detects CQ calls in group messages (and, if enabled, in messages to everybody) and fires <see cref="OnCqHeard"/>.
    /// For a message to everybody the group argument is "*".
    /// Rules:
    ///  - Only group messages (tabKey starts with '#') that pass the group filter, or messages to everybody
    ///    (tabKey "*", not ACK/position/telemetry) when <see cref="MeshcomSettings.CqOnBroadcastEnabled"/> is on.
    ///  - Message text must open with "CQ" as a standalone token (case-insensitive, see <see cref="IsCqCall"/>),
    ///    not glued to '/' or '-' (e.g. magazine "CQ/DL"), not "CQ?" and not "a CQ" / "no CQ".
    ///  - Messages addressed to a station ("@CALL ...") are ignored.
    ///  - Own callsign is suppressed.
    ///  - Nothing at all when <see cref="MeshcomSettings.CqAlertEnabled"/> is off.
    /// </summary>
    private void CheckCq(MeshcomMessage message, string tabKey, string myCallsign)
    {
        if (!_settings.CqAlertEnabled) return;
        bool toEverybody = tabKey == "*";
        if (toEverybody)
        {
            if (!_settings.CqOnBroadcastEnabled) return;
            if (message.IsAck || message.IsPositionBeacon || message.IsTelemetry) return;
        }
        else
        {
            if (!tabKey.StartsWith('#')) return;
            if (tabKey.Any(char.IsLetter)) return;   // "#DL6WAB" = direct message to a third station, not a group
        }
        if (string.IsNullOrWhiteSpace(message.Text)) return;
        if (string.IsNullOrWhiteSpace(message.From)) return;
        if (string.Equals(message.From, myCallsign, StringComparison.OrdinalIgnoreCase))
            return;

        // Group filter: only whitelisted groups (same logic as tab routing)
        bool groupAllowed = toEverybody || !_settings.GroupFilterEnabled
            || _settings.Groups.Contains(tabKey, StringComparer.OrdinalIgnoreCase);
        if (!groupAllowed) return;

        // "@DH1FR ..." is addressed to one specific station - a conversation, not a general CQ call
        if (message.Text.TrimStart().StartsWith('@')) return;

        if (!IsCqCall(message.Text)) return;

        // Extract group number from tabKey (strip '#')
        var group = toEverybody ? "*" : tabKey.TrimStart('#');
        _logger.LogInformation("CQ detected: From={From} Group={Group} Text={Text}",
            message.From, group, message.Text);
        OnCqHeard?.Invoke(message.From, group, message.Text);
    }

    private void NotifyChange()
    {
        OnChange?.Invoke();
    }

    /// <summary>
    /// Raises <see cref="OnChange"/> so the UI re-renders after an existing message was
    /// mutated in place (e.g. the KISS transport attaching a TX-result / msg_id to an
    /// outgoing row). Adds nothing to any collection.
    /// </summary>
    public void NotifyExternalChange() => NotifyChange();
}

