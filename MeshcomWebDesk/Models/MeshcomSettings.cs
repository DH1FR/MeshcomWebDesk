namespace MeshcomWebDesk.Models;

public class MeshcomSettings
{
    public const string SectionName = "Meshcom";

    // ── Multi-Node ────────────────────────────────────────────────────────
    /// <summary>
    /// List of configured MeshCom nodes.
    /// When this list is non-empty it takes precedence over the legacy
    /// <see cref="DeviceIp"/> / <see cref="DevicePort"/> / <see cref="ListenIp"/> /
    /// <see cref="ListenPort"/> properties, which are kept for backward compatibility.
    /// Exactly one entry must have <see cref="NodeProfile.IsPrimary"/> = true.
    /// </summary>
    public List<NodeProfile> Nodes { get; set; } = [];

    // ── Legacy / Primary node connection (used when Nodes list is empty) ──
    /// <summary>IP address to bind the UDP listener to (e.g. "0.0.0.0" for all interfaces).</summary>
    public string ListenIp { get; set; } = "0.0.0.0";

    /// <summary>UDP port to listen on for messages coming from the MeshCom device.</summary>
    public int ListenPort { get; set; } = 1799;

    /// <summary>IP address of the MeshCom device to send messages to.</summary>
    public string DeviceIp { get; set; } = "192.168.1.60";

    /// <summary>UDP port on the MeshCom device to send messages to.</summary>
    public int DevicePort { get; set; } = 1799;

    /// <summary>Own callsign used as sender in outgoing messages.</summary>
    public string MyCallsign { get; set; } = "NOCALL-1";

    /// <summary>Directory path for log files.</summary>
    public string LogPath { get; set; } = @"C:\Temp\Logs";

    /// <summary>Number of days to retain log files. Older files are deleted automatically.</summary>
    public int LogRetainDays { get; set; } = 30;

    /// <summary>
    /// When true, every UDP packet (RX and TX) is written to the log file at Information level.
    /// Useful for offline traffic analysis. Default is false.
    /// </summary>
    public bool LogUdpTraffic { get; set; } = false;

    /// <summary>
    /// Maximum number of entries kept in the monitor feed. Oldest entries are dropped first.
    /// Default is 1000.
    /// </summary>
    public int MonitorMaxMessages { get; set; } = 1000;

    /// <summary>
    /// Maximum number of messages kept per chat tab. Oldest entries are dropped first.
    /// 0 = unlimited. Default is 500.
    /// </summary>
    public int TabMaxMessages { get; set; } = 500;

    /// <summary>
    /// When true, only groups listed in <see cref="Groups"/> automatically get a chat tab.
    /// When false (default), every incoming group message opens a tab regardless of <see cref="Groups"/>.
    /// </summary>
    public bool GroupFilterEnabled { get; set; } = false;

    /// <summary>
    /// Whitelist of group names (e.g. "#OE", "#Test") for which a chat tab is automatically
    /// opened when a message arrives. Only evaluated when <see cref="GroupFilterEnabled"/> is true.
    /// </summary>
    public List<string> Groups { get; set; } = [];

    /// <summary>
    /// Watchlist callsigns. An entry without SSID (e.g. "DH1FR") matches all SSIDs of that
    /// base callsign (DH1FR, DH1FR-1, DH1FR-11, …). An entry with SSID (e.g. "DH1FR-1")
    /// only matches that exact callsign.
    /// </summary>
    public List<string> WatchCallsigns { get; set; } = [];

    /// <summary>
    /// Watchlist groups (e.g. "26261" or "#26261"). Every incoming text message addressed to one of
    /// these groups raises a watchlist alert (toast, sound, voice), independent of
    /// <see cref="GroupFilterEnabled"/> and of whether the group tab is open.
    /// </summary>
    public List<string> WatchGroups { get; set; } = [];

    /// <summary>
    /// Blacklisted callsigns. Messages from these stations appear only in the monitor – no chat tab,
    /// no direct-message/watchlist/CQ/bot handling. "DH1FR" or "DH1FR-*" matches every SSID of that base callsign,
    /// an entry with SSID (e.g. "DH1FR-55") matches exactly that callsign.
    /// </summary>
    public List<string> BlacklistCallsigns { get; set; } = [];

    /// <summary>React to incoming chat messages from watchlist callsigns (default: true).</summary>
    public bool WatchOnMessage { get; set; } = true;

    /// <summary>React to position beacons from watchlist callsigns (default: true).</summary>
    public bool WatchOnPosition { get; set; } = true;

    /// <summary>React to telemetry packets from watchlist callsigns (default: false – arrives periodically).</summary>
    public bool WatchOnTelemetry { get; set; } = false;

    /// <summary>React to APRS ACK packets from watchlist callsigns (default: false).</summary>
    public bool WatchOnAck { get; set; } = false;

    /// <summary>
    /// Alert (toast, tone and voice announcement) when somebody addresses us in a group with "@" and our
    /// callsign, e.g. "@DH1FR-4" (default: true). The message is marked in the chat either way.
    /// </summary>
    public bool MentionAlertEnabled { get; set; } = true;

    /// <summary>
    /// Show the number of unread messages in the browser tab: "(3) MeshCom WebDesk" plus a badge on the
    /// favicon (default: true). Counts only what nobody has really looked at yet.
    /// </summary>
    public bool TabTitleUnreadEnabled { get; set; } = true;

    /// <summary>
    /// Detect CQ calls at all and raise the CQ alert (toast, tone, voice, desktop notification) (default: true).
    /// When off, CQ calls are not evaluated - neither in groups nor to everybody.
    /// </summary>
    public bool CqAlertEnabled { get; set; } = true;

    /// <summary>
    /// Also detect CQ calls that are sent to everybody (the "All" tab), not only CQ in groups (default: true).
    /// Raises the same CQ alert (toast, tone, voice, desktop notification).
    /// </summary>
    public bool CqOnBroadcastEnabled { get; set; } = true;

    /// <summary>
    /// Show operating-system pop-ups (browser Notification API) for the alerts that also appear as toasts
    /// at the top right – only while nobody is looking at the page (default: false, the browser must grant permission).
    /// </summary>
    public bool DesktopNotifyEnabled { get; set; } = false;

    /// <summary>Desktop notification for watchlist callsign hits (needs <see cref="DesktopNotifyEnabled"/>).</summary>
    public bool DesktopNotifyWatchlist { get; set; } = true;

    /// <summary>Desktop notification for watched group hits.</summary>
    public bool DesktopNotifyWatchGroup { get; set; } = true;

    /// <summary>Desktop notification for CQ calls.</summary>
    public bool DesktopNotifyCq { get; set; } = true;

    /// <summary>Desktop notification for "@callsign" mentions in groups.</summary>
    public bool DesktopNotifyMention { get; set; } = true;

    /// <summary>Desktop notification for direct messages to us.</summary>
    public bool DesktopNotifyDirect { get; set; } = true;

    /// <summary>Desktop notifications without the system sound.</summary>
    public bool DesktopNotifySilent { get; set; } = false;

    /// <summary>
    /// How long (in minutes) the watchlist toast stays visible before auto-dismissing.
    /// Minimum 1, default 5.
    /// </summary>
    public int WatchAlertMinutes { get; set; } = 5;

    /// <summary>
    /// Directory path for persistent state storage (chat tabs, MH list, monitor feed).
    /// Data is loaded on startup and saved every 5 minutes and on graceful shutdown.
    /// </summary>
    public string DataPath { get; set; } = @"C:\Temp\MeshcomData";

    /// <summary>
    /// Address under which other devices (phone, tablet) reach this WebDesk, e.g. <c>https://webdesk.local:5163/</c>.
    /// Used for the QR code (nav bar 📱). Empty = worked out automatically; needed behind Docker or a reverse proxy.
    /// </summary>
    public string PublicBaseUrl { get; set; } = string.Empty;

    /// <summary>
    /// Hours added to incoming timestamps for local time display.
    /// Supports half-hour offsets (e.g. 5.5 for IST).
    /// Set to 0 when the host OS is already in the correct timezone.
    /// Default is 0.
    /// </summary>
    public double TimeOffsetHours { get; set; } = 0;

    /// <summary>
    /// When true, an automatic reply is sent once when a brand-new direct chat tab is
    /// opened by an incoming message (i.e. first contact from a callsign).
    /// Default is false.
    /// </summary>
    public bool AutoReplyEnabled { get; set; } = false;

    /// <summary>
    /// Text sent as the automatic reply. Only used when <see cref="AutoReplyEnabled"/> is true.
    /// </summary>
    public string AutoReplyText { get; set; } =
        "---=== MeshcomWebDesk - https://github.com/DH1FR/MeshcomWebDesk ===---";

    /// <summary>
    /// Delay in seconds before an automatic reply (bot command or auto-reply) is sent.
    /// Simulates a more natural response time. Range 0–30, default 3.
    /// </summary>
    public int ReplyDelaySeconds { get; set; } = 3;

    /// <summary>
    /// When true, incoming direct messages starting with -- are interpreted as bot commands.
    /// Default is false.
    /// </summary>
    public bool BotEnabled { get; set; } = false;

    /// <summary>
    /// User-defined bot commands appended to the built-in ones.
    /// Each entry maps a --name to a static response text or an external process.
    /// Response text supports the same {variable} placeholders as AutoReplyText.
    /// </summary>
    public List<BotCommandEntry> BotCommands { get; set; } = [];

    /// <summary>
    /// Directory that contains executable files for external bot commands.
    /// Only files inside this directory may be executed (no path traversal).
    /// Supported extensions: .exe, .ps1, .bat, .cmd, .py.
    /// </summary>
    public string BotExternalCommandsPath { get; set; } = string.Empty;

    /// <summary>
    /// When true, a beacon message is sent periodically to <see cref="BeaconGroup"/>.
    /// Default is false.
    /// </summary>
    public bool BeaconEnabled { get; set; } = false;

    /// <summary>
    /// Target group for the beacon (e.g. "#262"). The leading '#' is stripped before sending.
    /// Only used when <see cref="BeaconEnabled"/> is true.
    /// </summary>
    public string BeaconGroup { get; set; } = string.Empty;

    /// <summary>
    /// Text transmitted as the beacon. Only used when <see cref="BeaconEnabled"/> is true.
    /// </summary>
    public string BeaconText { get; set; } = string.Empty;

    /// <summary>
    /// Interval between beacon transmissions in hours. Minimum value is 1.
    /// Only used when <see cref="BeaconEnabled"/> is true. Default is 1.
    /// </summary>
    public int BeaconIntervalHours { get; set; } = 1;

    /// <summary>
    /// List of calendar-based beacon entries. Each entry defines a recurring event
    /// (e.g. club meeting every first Friday) and the announcement lead times.
    /// </summary>
    public List<CalendarBeaconEntry> CalendarBeacons { get; set; } = [];

    /// <summary>
    /// When true, telemetry data is periodically read from <see cref="TelemetryFilePath"/>
    /// and sent as a text message to <see cref="TelemetryGroup"/>.
    /// </summary>
    public bool TelemetryEnabled { get; set; } = false;

    /// <summary>Full path to the JSON file that provides the telemetry values.</summary>
    public string TelemetryFilePath { get; set; } = string.Empty;

    /// <summary>Target group for telemetry messages (e.g. "#262").</summary>
    public string TelemetryGroup { get; set; } = string.Empty;

    /// <summary>
    /// Comma-separated list of hours (0–23) at which telemetry is sent each day.
    /// Example: "11,15" sends at 11:00 and 15:00. Empty string disables scheduled sending.
    /// </summary>
    public string TelemetryScheduleHours { get; set; } = "11";

    /// <summary>
    /// Mapping of JSON file keys to display label and unit for the telemetry message.
    /// Up to 5 entries are recommended to keep the message within the MeshCom 150-char limit.
    /// </summary>
    public List<TelemetryMappingEntry> TelemetryMapping { get; set; } = [];

    /// <summary>
    /// When true, the POST /api/telemetry endpoint accepts telemetry JSON from external
    /// sources (e.g. Home Assistant) and writes it to <see cref="TelemetryFilePath"/>.
    /// </summary>
    public bool TelemetryApiEnabled { get; set; } = false;

    /// <summary>
    /// Optional API key for the POST /api/telemetry endpoint.
    /// When non-empty the caller must supply a matching X-Api-Key request header.
    /// Leave empty to disable authentication (only recommended in trusted networks).
    /// </summary>
    public string TelemetryApiKey { get; set; } = string.Empty;

    /// <summary>
    /// When true, on each scheduled telemetry run (or manual "send now"), the values whose
    /// <see cref="TelemetryMappingEntry.WeatherRole"/> matches one of the 7 fixed extudp fields
    /// (temp/humidity/pressure/temp2/qnh/gasres/co2) are additionally sent as a native
    /// <c>{"type":"tele","temp":...,...}</c> UDP telegram directly to the node. The node writes
    /// each field into its own sensor variables and immediately re-beacons its position, so the
    /// values appear embedded in the position comment exactly like a real onboard sensor would.
    /// Works independently of <see cref="TelemetryGroup"/> / the text-message telemetry path.
    /// </summary>
    public bool TelemetryExtUdpEnabled { get; set; } = false;

    /// <summary>
    /// Minimum time (in minutes) between two extudp "tele" sends. The node applies no rate
    /// limiting of its own for externally pushed telemetry (it forwards every accepted packet
    /// immediately via LoRa and queues it in a shared TX ring buffer also used by chat/position),
    /// so this throttle is the only guard against flooding the mesh / overflowing that buffer
    /// when a source value jitters. Only sends that also carry a changed value are throttled;
    /// unchanged values never trigger a send regardless of this interval.
    /// </summary>
    public int TelemetryExtUdpMinIntervalMinutes { get; set; } = 10;

    /// <summary>
    /// UI language. Supported values: "de" (German, default) and "en" (English).
    /// </summary>
    public string Language { get; set; } = "de";

    /// <summary>Appearance / theming: active theme and user-defined custom themes.</summary>
    public AppearanceSettings Appearance { get; set; } = new();

    /// <summary>Optional database sink. Set Provider to "mysql" or "influxdb2" to activate.</summary>
    public DatabaseSettings Database { get; set; } = new();

    /// <summary>Optional webhook: HTTP POST on incoming messages, position beacons and/or telemetry.</summary>
    public WebhookSettings Webhook { get; set; } = new();

    /// <summary>Optional MQTT integration: publish events to a broker and/or receive send-commands.</summary>
    public MqttSettings Mqtt { get; set; } = new();

    /// <summary>Optional KISS hub: re-serve a KISS node's traffic to several downstream apps.</summary>
    public KissHubSettings KissHub { get; set; } = new();

    /// <summary>Optional external weather data provider (AWEKAS, Weather Underground).</summary>
    public WeatherApiSettings WeatherApi { get; set; } = new();

    /// <summary>
    /// User-defined group labels. Key = group number (e.g. "262"), Value = display name.
    /// Used to show a human-readable name below the group tab title in the chat UI.
    /// Pre-filled with the official MeshCom GRC group list (icssw.org/meshcom-grc-gruppen/).
    /// </summary>
    public List<GroupLabelEntry> GroupLabels { get; set; } = [];

    /// <summary>
    /// Maximum age of MH list entries in hours. Entries whose <c>LastHeard</c> timestamp is
    /// older than this value are automatically removed from the MH list and the map.
    /// Set to 0 to disable automatic removal. Default is 0.
    /// Examples: 2 = 2 hours, 24 = 1 day, 168 = 1 week.
    /// </summary>
    public int MhMaxAgeHours { get; set; } = 0;

    /// <summary>
    /// Migration: old setting stored age in days. When present and <see cref="MhMaxAgeHours"/>
    /// is still 0, the value is multiplied by 24 and written to <see cref="MhMaxAgeHours"/>
    /// by <see cref="Services.MhMaxAgeMigration"/>.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int MhMaxAgeDays { get; set; } = 0;

    /// <summary>Optional QRZ.com XML API integration for callsign lookups in the MH list.</summary>
    public QrzSettings Qrz { get; set; } = new();

    /// <summary>Optional OpenAI integration for QSO conversation summaries.</summary>
    public AiSettings Ai { get; set; } = new();

    /// <summary>
    /// User-defined quick-text buttons shown in the send bar flyout.
    /// Clicking a button loads the text into the input field for review before sending.
    /// </summary>
    public List<QuickTextEntry> QuickTexts { get; set; } = [];

    // ── Station / RF parameters ──────────────────────────────────────────

    /// <summary>Transmitter output power in dBm (e.g. 20 = 100 mW). Default: 20 dBm.</summary>
    public int TxPowerDbm { get; set; } = 20;

    /// <summary>
    /// Coaxial cable type key used to look up loss per 10 m at the configured frequency.
    /// Supported values: "none", "rg174", "rg58", "rg213", "h155", "aircell7", "lmr400",
    /// "lmr200", "lmr240", "lmr600", "ecoflex10", "ecoflex15", "h2000flex", "cfd400",
    /// "rg8x", "rg8", "custom".
    /// Default: "rg213".
    /// </summary>
    public string CableType { get; set; } = "rg213";

    /// <summary>
    /// Manual cable loss in dB per 10 m, used when CableType == "custom".
    /// Default: 1.0 dB/10m.
    /// </summary>
    public double CustomCableLossDbPer10m { get; set; } = 1.0;

    /// <summary>Total coaxial cable length in metres. Default: 5 m.</summary>
    public double CableLengthM { get; set; } = 5.0;

    /// <summary>Antenna gain in dBi. Default: 2.15 dBi (half-wave dipole).</summary>
    public double AntennaGainDbi { get; set; } = 2.15;

    /// <summary>Free-text antenna type description, e.g. "Dipol", "Yagi 3-El.", "Groundplane". Default: empty.</summary>
    public string AntennaType { get; set; } = string.Empty;

    /// <summary>Antenna height above ground level in metres. Default: 5 m.</summary>
    public double AntennaHeightM { get; set; } = 5.0;

    /// <summary>Operating frequency in MHz. Default: 433.175 MHz.</summary>
    public double FrequencyMhz { get; set; } = 433.175;

    /// <summary>
    /// System margin in dB subtracted from the link budget before FSPL radius calculation.
    /// Accounts for terrain, ground effects, polarisation loss etc.
    /// Typical value: 30 dB. Higher = smaller (more realistic) circle.
    /// </summary>
    public double SystemMarginDb { get; set; } = 30.0;

    /// <summary>
    /// When true, own outgoing messages are displayed left-aligned (like incoming messages)
    /// instead of the default right-aligned layout.
    /// </summary>
    public bool OwnMessagesAlignLeft { get; set; } = false;

    /// <summary>
    /// When true, text emoticons typed into the message field (e.g. <c>;-)</c>) are converted to emoji
    /// (see <see cref="Services.EmoticonConverter"/>). On by default.
    /// </summary>
    public bool EmoticonsToEmoji { get; set; } = true;

    /// <summary>
    /// Minimum wait time between two transmissions in seconds.
    /// 0 = disabled. Valid range when enabled: 5–60 s.
    /// </summary>
    public int TxCooldownSeconds { get; set; } = 5;

    /// <summary>
    /// When true, gateway stations (fetched from the configured MeshCom dashboard(s)) are
    /// highlighted with a special colour and 🌐 symbol in the MH list and on the map.
    /// </summary>
    public bool GatewayHighlightEnabled { get; set; } = true;

    /// <summary>
    /// When true, direct chat tabs show an online dot derived from the dashboard's
    /// <c>nodes.html</c> (server last-seen) and the local MH list.
    /// </summary>
    public bool PresenceEnabled { get; set; } = true;

    /// <summary>Last activity younger than this (minutes) = online (green).</summary>
    public int PresenceFreshMinutes { get; set; } = 45;

    /// <summary>Last activity younger than this (minutes) = uncertain (yellow); older = offline.</summary>
    public int PresenceStaleMinutes { get; set; } = 120;

    /// <summary>
    /// Built-in gateway dashboard preset(s) for the highlight list.
    /// Allowed values: "all" (every preset below, default), "oe" (meshcom.oevsv.at), "dl" (meshcom.hamnet.network),
    /// "it" (meshcom.dig-italia.it), "hb" (meshcom.emcomm.ch), "sp" (sp.meshcom.pl), the legacy "both" alias (= oe + dl), "none",
    /// or a space-separated combination (e.g. "oe it").
    /// User-defined sources in <see cref="GatewaySources"/> are always merged on top.
    /// </summary>
    public string GatewayServer { get; set; } = "all";

    /// <summary>
    /// One-time migration marker (v1.18.4): every installation is switched
    /// to "all" once, whatever was stored before. Written as <c>true</c> by every save, so any
    /// later deliberate choice is kept. Not shown in the UI.
    /// </summary>
    public bool GatewayAllDefaultApplied { get; set; }

    /// <summary>
    /// User-defined gateway dashboard sources, merged with the <see cref="GatewayServer"/> preset(s).
    /// Each URL must point to the <c>rakgw.html</c> page of a MeshCom dashboard.
    /// </summary>
    public List<GatewaySourceEntry> GatewaySources { get; set; } = [];

    /// <summary>
    /// User-defined web pages shown in the embedded "Web" view (nav tab next to Map).
    /// The tab is only visible when at least one enabled entry exists.
    /// </summary>
    public List<WebLinkEntry> WebLinks { get; set; } = [];

    // ── Telnet / Console ─────────────────────────────────────────────────

    /// <summary>When true, a Console tab is shown.</summary>
    public bool TelnetEnabled { get; set; } = false;

    /// <summary>Console mode: "tls" (default), "serial", or "hmac" (NET Console).</summary>
    public string ConsoleMode { get; set; } = "tls";

    /// <summary>TCP port for the TLS Telnet connection. Default: 2323.</summary>
    public int TelnetPort { get; set; } = 2323;

    /// <summary>Password sent after the TLS handshake. Stored encrypted (dp: prefix).</summary>
    public string TelnetPassword { get; set; } = string.Empty;

    /// <summary>
    /// SHA-256 fingerprint of the trusted node certificate (hex, no colons).
    /// Empty = first-connect mode: accept any cert and expose fingerprint for user confirmation.
    /// </summary>
    public string TelnetCertThumbprint { get; set; } = string.Empty;

    /// <summary>Serial port name for serial console mode, e.g. COM3 or /dev/ttyUSB0.</summary>
    public string SerialPortName { get; set; } = string.Empty;

    /// <summary>Baud rate for serial console mode. Default: 115200.</summary>
    public int SerialBaudRate { get; set; } = 115200;

    /// <summary>
    /// When true, all console output is written to a daily log file in the log directory
    /// (console-{IP}-{date}.log). Used in legacy single-node and serial mode.
    /// For multi-node TLS/NET mode, ConsoleLogEnabled is set per NodeProfile.
    /// </summary>
    public bool ConsoleLogEnabled { get; set; } = false;

    // ── License ──────────────────────────────────────────────────────────

    /// <summary>
    /// Application license token (base64.signature format).
    /// Issued by DH1FR after a coffee donation. Leave empty to run unlicensed.
    /// The token is bound to <see cref="MyCallsign"/> without SSID.
    /// </summary>
    public string LicenseToken { get; set; } = string.Empty;
}
