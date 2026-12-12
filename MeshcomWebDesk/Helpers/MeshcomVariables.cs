namespace MeshcomWebDesk.Helpers;

/// <summary>
/// One template variable as offered to the user.
/// </summary>
/// <param name="Token">The placeholder including braces, e.g. <c>{mycall}</c>.</param>
/// <param name="De">German description.</param>
/// <param name="En">English description (also the translation key for es/fr/it).</param>
/// <param name="Example">Example value shown in the reference tables; empty for values computed at display time.</param>
/// <param name="QrzCached">True when the value is only available once the callsign is in the QRZ cache.</param>
/// <param name="InPicker">False for variables that are not useful to insert from the <c>{}</c> picker.</param>
/// <param name="Numeric">True when the value is a number (possibly with a unit); inside an expression block
/// (<c>{=…}</c>) such a variable is the bare number, e.g. <c>22.5</c> for <c>22.5°C</c>.</param>
public sealed record VariableDef(
    string Token, string De, string En,
    string Example = "", bool QrzCached = false, bool InPicker = true, bool Numeric = false);

/// <summary>
/// Single source of truth for the template variables that
/// <see cref="Services.MeshcomUdpService.ExpandVariables"/> resolves. The <c>{}</c> picker in the send bar
/// and the variable reference tables in Settings are both generated from this list, so a new
/// variable only has to be added here (plus its resolution in <c>ExpandVariables</c>).
/// Single telemetry values (<c>{tele:Label}</c>, <c>{temp}</c> …) are not listed here – they depend
/// on the configured telemetry mapping and are added dynamically.
/// </summary>
public static class MeshcomVariables
{
    public static readonly IReadOnlyList<VariableDef> All =
    [
        new("{mycall}",            "Eigenes Rufzeichen",                  "Own callsign"),
        new("{callsign}",          "Rufzeichen Gesprächspartner",         "Chat partner callsign",             "OE1KBC-1"),
        new("{dest-name}",         "Vorname (QRZ)",                       "First name (QRZ)",                  "Max",        QrzCached: true),
        new("{dest-loc}",          "Standort (QRZ)",                      "Location (QRZ)",                    "Wien",       QrzCached: true),
        new("{mylocator}",         "Eigener QTH-Locator",                 "Own QTH Locator",                   "JN48qn"),
        new("{locator}",           "QTH-Locator (Gesprächspartner)",      "QTH Locator (partner)",             "JN48qn"),
        new("{rssi}",              "RSSI (letzter Empfang)",              "RSSI (last RX)",                    "-85", Numeric: true),
        new("{snr}",               "SNR (letzter Empfang)",               "SNR (last RX)",                     "9.5", Numeric: true),
        new("{hw}",                "Hardware-Typ",                        "Hardware type",                     "T-BEAM"),
        new("{route}",             "Relay-Pfad",                          "Relay path",                        "OE1KBC → DB0TAW"),
        new("{hops}",              "Anzahl Relay-Hops",                   "Relay hop count",                   "1", Numeric: true),
        new("{srctype}",           "Verbindungstyp (roh)",                "Connection type (raw)",             "lora",       InPicker: false),
        new("{srctype-label}",     "Verbindungstyp (lesbar)",             "Connection type (readable)",        "LoRa",       InPicker: false),
        new("{date}",              "Aktuelles Datum",                     "Current date"),
        new("{time}",              "Aktuelle Uhrzeit",                    "Current time"),
        new("{hour}",              "Aktuelle Stunde (00–23)",             "Current hour (00–23)",              "14", InPicker: false, Numeric: true),
        new("{minute}",            "Aktuelle Minute (00–59)",             "Current minute (00–59)",            "05", InPicker: false, Numeric: true),
        new("{weekday}",           "Wochentag (1 = Montag … 7 = Sonntag)", "Weekday (1 = Monday … 7 = Sunday)", "5",  InPicker: false, Numeric: true),
        new("{day}",               "Tag im Monat (1–31)",                 "Day of month (1–31)",               "11", InPicker: false, Numeric: true),
        new("{month}",             "Monat (1–12)",                        "Month (1–12)",                      "12", InPicker: false, Numeric: true),
        new("{last-qso}",          "Letztes QSO mit diesem Rufzeichen",   "Last QSO with this callsign"),
        new("{telemetry}",         "Telemetrie-String (aus JSON-Datei)",  "Telemetry string (from JSON file)", "Temp=22.5°C Hum=60%"),
        new("{node-temp}",         "Temperatur des Haupt-Nodes",          "Main node temperature",             "22.5°C", Numeric: true),
        new("{node-temp2}",        "Temperatur 2 des Haupt-Nodes (OneWire)", "Main node temperature 2 (OneWire)", "18.0°C", Numeric: true),
        new("{node-hum}",          "Luftfeuchte des Haupt-Nodes",         "Main node humidity",                "61%", Numeric: true),
        new("{node-press}",        "Luftdruck des Haupt-Nodes",           "Main node air pressure",            "1013.3 hPa", Numeric: true),
        new("{node-batt}",         "Akkustand des Haupt-Nodes",           "Main node battery level",           "85%", Numeric: true),
        new("{node-alt}",          "Höhe des Haupt-Nodes",                "Main node altitude",                "310 m", Numeric: true),
        new("{dest-temp}",         "Temperatur des Gesprächspartners",    "Partner temperature",               "21.0°C", Numeric: true),
        new("{dest-temp2}",        "Temperatur 2 des Gesprächspartners (OneWire)", "Partner temperature 2 (OneWire)", "17.5°C", Numeric: true),
        new("{dest-hum}",          "Luftfeuchte des Gesprächspartners",   "Partner humidity",                  "58%", Numeric: true),
        new("{dest-press}",        "Luftdruck des Gesprächspartners",     "Partner air pressure",              "1012.8 hPa", Numeric: true),
        new("{dest-batt}",         "Akkustand des Gesprächspartners",     "Partner battery level",             "72%", Numeric: true),
        new("{node-firmware}",     "Node-Firmware",                       "Node firmware",                     "4.35"),
        new("{node-hw}",           "Node-Hardware",                       "Node hardware",                     "T-BEAM"),
        new("{version}",           "App-Version",                         "App version"),
        new("{my-tx-power}",       "Sendeleistung der eigenen Station",   "Own station TX power",              "22 dBm", Numeric: true),
        new("{my-eirp}",           "Effektive Strahlungsleistung (EIRP)", "Effective isotropic radiated power (EIRP)", "23.50 dBm", Numeric: true),
        new("{my-antenna}",        "Antennengewinn der eigenen Station",  "Own station antenna gain",          "2.5 dBi", Numeric: true),
        new("{my-antenna-type}",   "Antennentyp der eigenen Station",     "Own station antenna type",          "Dipol"),
        new("{my-antenna-height}", "Antennenhöhe der eigenen Station",    "Own station antenna height",        "10 m", Numeric: true),
        new("{my-freq}",           "Sendefrequenz der eigenen Station",   "Own station frequency",             "433.175 MHz", Numeric: true),
    ];

    private static readonly Dictionary<string, VariableDef> ByName =
        All.ToDictionary(d => d.Token.Trim('{', '}'), StringComparer.OrdinalIgnoreCase);

    /// <summary>The definition of the variable called <paramref name="name"/> (without braces), or null.</summary>
    public static VariableDef? Find(string name) => ByName.GetValueOrDefault(name.Trim());

    /// <summary>
    /// Variables whose value needs a database query or a file read; the picker resolves them
    /// after it has opened. Everything else resolves instantly.
    /// </summary>
    public static bool IsSlow(string token) => token is "{last-qso}" or "{telemetry}";
}
