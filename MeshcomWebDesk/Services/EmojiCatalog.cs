using MeshcomWebDesk.Helpers;

namespace MeshcomWebDesk.Services;

/// <summary>One emoji of the picker. <see cref="Codes"/> are the optional <c>:shortcodes:</c> (without colons).</summary>
public sealed record EmojiEntry(string Emoji, string[] Codes)
{
    /// <summary>Bytes in the LoRa packet: non-ASCII is sent as \uXXXX (6 bytes per UTF-16 unit, 12 for most emoji).</summary>
    public int JsonBytes { get; } = MessageValidator.JsonEncodedLength(Emoji);

    /// <summary>Tooltip: shortcodes (if any) and the packet cost.</summary>
    public string Tooltip =>
        (Codes.Length > 0 ? string.Join(' ', Codes.Select(c => $":{c}:")) + " · " : "") + JsonBytes + " B";
}

public sealed record EmojiCategory(string Icon, string De, string En, IReadOnlyList<EmojiEntry> Items);

/// <summary>
/// Curated emoji for the picker in the send bar (for systems without an emoji keyboard: RDP, Windows Server, Linux, Pi).
/// Deliberately small (more than 200 entries, a few KB): single emoji only – no skin tones and no ZWJ sequences, which
/// would cost many bytes in the packet – and nothing newer than Unicode Emoji 11 (2018), so Windows 10 and older Linux
/// fonts still draw them. Emoji whose default look is a text symbol carry U+FE0F so they come out in colour.
/// Every <c>:shortcode:</c> also works as typed text (see <see cref="EmoticonConverter"/>).
/// </summary>
public static class EmojiCatalog
{
    private static EmojiEntry E(string emoji, params string[] codes) => new(emoji, codes);

    public static readonly IReadOnlyList<EmojiCategory> Categories =
    [
        new("😀", "Gesichter", "Faces",
        [
            E("😀", "grin"), E("😃"), E("😄", "smile"), E("😁"), E("😆", "laugh"), E("😅"), E("😂", "joy"), E("🤣", "rofl"),
            E("🙂"), E("🙃"), E("😉", "wink"), E("😊", "blush"), E("😇", "angel"), E("🥰"), E("😍", "love"), E("😘", "kiss", "88"),
            E("😋"), E("😛"), E("😜"), E("🤪"), E("😎", "cool"), E("🤓"), E("🤩"), E("🥳", "party"),
            E("😏"), E("😐"), E("😑"), E("🙄", "eyeroll"), E("😬"), E("😒"), E("😔"), E("😟"),
            E("🙁"), E("😮"), E("😲"), E("😳"), E("🥺"), E("😢", "sad"), E("😭", "cry"), E("😱", "scream"),
            E("😤"), E("😠", "angry"), E("😡"), E("🤔", "think"), E("🤗", "hug"), E("🤫"), E("😴", "sleep"), E("🤒"),
            E("🥵", "hot"), E("🥶", "cold"), E("😷"),
        ]),
        new("👍", "Gesten", "Gestures",
        [
            E("👍", "thumbsup", "yes"), E("👎", "thumbsdown", "no"), E("👌", "ok"), E("✌️", "peace"), E("🤞", "fingers"),
            E("🤟"), E("🤝", "handshake"), E("👏", "clap"), E("🙌", "hooray"), E("🙏", "pray", "thanks"),
            E("💪", "muscle"), E("👋", "wave", "73"), E("🤙", "call"), E("✋"), E("👀", "eyes"),
        ]),
        new("📡", "Amateurfunk", "Ham radio",
        [
            E("📡", "antenna"), E("📻", "radio"), E("🗼", "mast"), E("📟", "node"), E("📶", "signal"), E("🛰️", "satellite"),
            E("🎙️", "ptt"), E("🎛️", "knobs"), E("🌐", "dx"), E("🌌", "eme"), E("🌠", "meteor"), E("🚨", "emergency"),
            E("🆘", "sos"), E("📬", "qsl"), E("✉️", "mail"), E("🧰", "toolbox"), E("📊", "stats"), E("📈", "trend"),
            E("🔭", "los"), E("🛸", "ufo"), E("⛰️", "mountain", "sota"), E("⛺", "tent", "fieldday"),
        ]),
        new("💻", "Technik", "Tech",
        [
            E("📱", "phone"), E("☎️"), E("🔋", "battery"),
            E("🔌", "plug"), E("💡", "idea"), E("🔦"), E("💻", "laptop"), E("🖥️"), E("⌨️"),
            E("🎧", "headset"), E("🎤", "mic"), E("🔊", "loud"), E("🔇", "mute"), E("📍", "pin"), E("🧭", "compass"),
            E("🗺️", "map"), E("📢", "announce"), E("🔔", "bell"), E("🔑", "key"), E("🔧", "wrench"),
            E("⚙️", "gear"), E("🧲"), E("⏰", "alarm"), E("⏳", "hourglass"), E("📅", "date"), E("🔒", "lock"),
            E("📷", "camera"), E("📝", "memo"), E("📎"),
        ]),
        new("☀️", "Wetter & Natur", "Weather & nature",
        [
            E("☀️", "sun", "solar"), E("🌤️"), E("⛅", "partly"), E("☁️", "cloud"), E("🌧️", "rain"), E("⛈️", "thunder"),
            E("🌨️"), E("❄️", "snow"), E("🌬️", "wind"), E("🌫️", "fog"), E("🌈", "rainbow"), E("🌙", "moon"),
            E("⭐", "star"), E("🌟"), E("⚡", "lightning"), E("🔥", "fire"), E("💧", "drop"), E("🌊", "sea"),
            E("🌡️", "thermometer"), E("🏔️"), E("🌲", "tree"), E("🌳", "pota"), E("🌻"),
            E("🌍", "earth"), E("🍀", "clover"),
        ]),
        new("🚗", "Orte & Reisen", "Travel & places",
        [
            E("🏠", "home"), E("🏢"), E("🏕️", "camping"), E("🚗", "car"), E("🚌", "bus"),
            E("🚲", "bike"), E("🏍️"), E("✈️", "plane"), E("🚁"), E("🚀", "rocket"), E("⛵", "boat"),
            E("🚢"), E("🚂", "train"), E("🏖️"), E("🚩", "flag"), E("🏁"), E("⛽"), E("🅿️"), E("🚧"),
        ]),
        new("☕", "Essen & Trinken", "Food & drink",
        [
            E("☕", "coffee"), E("🍺", "beer"), E("🍻"), E("🍷", "wine"), E("🥂"), E("🍕", "pizza"),
            E("🍔"), E("🌭"), E("🍰", "cake"), E("🎂"), E("🍪"), E("🍎"),
            E("🍌"), E("🥐"), E("🍳"), E("🥓"), E("🍖"), E("🍦"), E("🍫"), E("🥤"),
        ]),
        new("❤️", "Symbole", "Symbols",
        [
            E("❤️", "heart"), E("🧡"), E("💛"), E("💚"), E("💙"), E("💜"), E("🖤"), E("💔", "brokenheart"),
            E("✅", "check"), E("❌", "x"), E("⚠️", "warning"), E("❗", "exclamation"), E("❓", "question"), E("➕"), E("➖"),
            E("➡️"), E("⬅️"), E("⬆️"), E("⬇️"), E("🔴", "red"), E("🔵", "blue"),
            E("🔝"), E("💯", "100"), E("ℹ️", "info"), E("♻️"), E("🚫"), E("⛔"), E("🎉", "tada"), E("🎊"),
            E("🎁", "gift"), E("🏆", "trophy"), E("🥇"), E("🎵", "music"), E("🎶"),
        ]),
    ];

    private static readonly Lazy<Dictionary<string, EmojiEntry>> _byEmoji = new(() =>
        Categories.SelectMany(c => c.Items).GroupBy(e => e.Emoji).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal));

    /// <summary>The catalog entry for an emoji, or null (used to resolve the "recently used" list from the browser).</summary>
    public static EmojiEntry? Find(string emoji) => _byEmoji.Value.GetValueOrDefault(emoji);

    /// <summary><c>:code:</c> → emoji for every shortcode; merged into <see cref="EmoticonConverter.Map"/>.</summary>
    public static IEnumerable<KeyValuePair<string, string>> ShortCodes =>
        Categories.SelectMany(c => c.Items).SelectMany(e => e.Codes.Select(code => KeyValuePair.Create($":{code}:", e.Emoji)));
}
