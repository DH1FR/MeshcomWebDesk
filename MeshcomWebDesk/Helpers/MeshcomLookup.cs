namespace MeshcomWebDesk.Helpers;

/// <summary>
/// Static lookup tables for MeshCom protocol constants.
/// Source: https://icssw.org/meshcom-2-0-protokoll/
///         https://github.com/icssw-org/MeshCom-Firmware (README – Hardware ID table)
/// </summary>
public static class MeshcomLookup
{
    /// <summary>
    /// Maps hardware_id to a short human-readable name.
    /// Returns "HW-{id}" for unknown IDs.
    /// </summary>
    public static string HwName(int? hwId) => hwId switch
    {
        1  => "TLORA-V2",
        2  => "TLORA-V1",
        3  => "TLORA-V2.1",
        4  => "T-BEAM",
        5  => "T-BEAM-1268",
        6  => "T-BEAM-0.7",
        7  => "T-ECHO",
        8  => "T-DECK",
        9  => "RAK4631",
        10 => "HELTEC-V2",
        11 => "HELTEC-V1",
        12 => "T-BEAM-AXP",
        39 => "EBYTE-E22",
        40 => "T5-EPAPER",
        41 => "HELTEC-TRACK",
        42 => "HELTEC-STICK",
        43 => "HELTEC-V3",
        44 => "HELTEC-E290",
        45 => "T-BEAM-1262",
        46 => "T-DECK-PLUS",
        47 => "TBEAM-SUP",
        48 => "EBYTE-E22-S3",
        49 => "T-LORA-PAGER",
        50 => "T-DECK-PRO",
        51 => "T-BEAM-1W",
        52 => "HELTEC-V4",
        53 => "T-ETH-ELITE",
        54 => "HELTEC-T114",
        55 => "T3-S3-V1.3",
        56 => "T-CONNECT-PRO",
        57 => "HELTEC-WPAPER",
        58 => "HELTEC-E213",
        59 => "ESP32-LORAPRS-E22",
        60 => "ESP32-LORAPRS-RA01",
        61 => "T-WATCH-S3",
        62 => "FAKETEC-V4",
        63 => "EBYTE-EORA-S3",
        64 => "KFR-LR2012-V1",
        null => string.Empty,
        var id => $"HW-{id}"
    };

    /// <summary>
    /// Maps hardware_id to a small glyph for compact UI badges/buttons, for the handful of
    /// hardware types with a visually distinctive form factor. Returns empty string for the
    /// generic LoRa boards (T-BEAM/TLORA/HELTEC/...), where no icon would be meaningful.
    /// Includes a trailing space when non-empty so callers can concatenate directly with HwName.
    /// </summary>
    public static string HwIcon(int? hwId) => hwId switch
    {
        8 or 46 or 50 => "⌨️ ",  // T-DECK / T-DECK-PLUS / T-DECK-PRO
        53            => "🔌 ",  // T-ETH-ELITE
        61            => "⌚ ",  // T-WATCH-S3
        _             => string.Empty
    };

    /// <summary>
    /// Maps an APRS symbol (table + code, from the ext-udp "aprs_symbol"/"aprs_symbol_group" fields) to a
    /// glyph for the handful of common primary-table symbols. Returns empty string for anything else,
    /// so callers can fall back to showing the raw symbol code.
    /// </summary>
    public static string AprsSymbolIcon(string? symbol, string? group)
    {
        if (string.IsNullOrEmpty(symbol) || group != "/") return string.Empty;
        return symbol[0] switch
        {
            '>' => "🚗", '<' => "🏍️", 'k' => "🚚", 'b' => "🚲", '[' => "🏃", 'Y' => "⛵", 'O' => "🎈",
            '-' => "🏠", '#' => "📡", 'r' => "📡", '_' => "🌦️", 'a' => "🚑", 'U' => "🚌", 'f' => "🚒",
            'j' => "🚙", 'u' => "🚛", 's' => "🚤", '\'' => "✈️", '^' => "✈️", 'X' => "🚁", '=' => "🚂",
            _   => string.Empty
        };
    }

    /// <summary>
    /// Builds a display firmware string from the raw firmware value and sub-version character.
    /// Handles both integer (35) and string ("4.35") firmware values.
    /// Returns empty string when firmware is 0 or missing.
    /// </summary>
    public static string FormatFirmware(string? rawFirmware, string? fwSub)
    {
        if (string.IsNullOrEmpty(rawFirmware) || rawFirmware == "0")
            return string.Empty;

        // Firmware can be "4.35" (string) or "35" / "435" (integer as string)
        // If it looks like a plain integer, format as "major.minor":
        //   >= 100  → major = intVer / 100, minor = intVer % 100  (e.g. 435 → 4.35)
        //   < 100   → major = 4 (MeshCom 4.x series), minor = intVer  (e.g. 35 → 4.35)
        var display = rawFirmware;
        if (int.TryParse(rawFirmware, out var intVer) && intVer > 0 && !rawFirmware.Contains('.'))
            display = intVer >= 100
                ? $"{intVer / 100}.{intVer % 100:D2}"
                : $"4.{intVer:D2}";

        // Append sub-version letter if meaningful (not "#" which means unknown)
        if (!string.IsNullOrEmpty(fwSub) && fwSub != "#")
            display += fwSub;

        return display;
    }
}
