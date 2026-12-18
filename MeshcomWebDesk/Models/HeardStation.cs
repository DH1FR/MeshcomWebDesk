namespace MeshcomWebDesk.Models;

/// <summary>
/// Represents a station that has been heard via the MeshCom network.
/// Updated on every received message from that callsign.
/// </summary>
public class HeardStation
{
    /// <summary>Sender callsign.</summary>
    public string Callsign { get; set; } = string.Empty;

    /// <summary>Timestamp when this station was heard for the first time.</summary>
    public DateTime FirstHeard { get; set; }

    /// <summary>Timestamp of the most recent received message.</summary>
    public DateTime LastHeard { get; set; }

    /// <summary>Total number of received messages from this station.</summary>
    public int MessageCount { get; set; }

    /// <summary>Destination of the last message ("*", callsign, or group).</summary>
    public string LastDestination { get; set; } = string.Empty;

    /// <summary>Text of the last received message.</summary>
    public string LastMessage { get; set; } = string.Empty;

    /// <summary>RSSI of the last received LoRa frame, if available.</summary>
    public int? LastRssi { get; set; }

    /// <summary>SNR of the last received LoRa frame, if available.</summary>
    public double? LastSnr { get; set; }

    /// <summary>Last known GPS latitude (decimal degrees), null if never received.</summary>
    public double? Latitude { get; set; }

    /// <summary>Last known GPS longitude (decimal degrees), null if never received.</summary>
    public double? Longitude { get; set; }

    /// <summary>Last known altitude in metres, null if never received.</summary>
    public int? Altitude { get; set; }

    /// <summary>Timestamp when the GPS position was last updated.</summary>
    public DateTime? LastPositionTime { get; set; }

    /// <summary>Battery level in percent (from "batt" field in position/telemetry packets).</summary>
    public int? Battery { get; set; }

    /// <summary>
    /// Neighbour count from the "/N" APRS comment extension of the last position beacon
    /// (only available when this node is reached over KISS/TCP). Null when never reported.
    /// </summary>
    public int? NeighbourCount { get; set; }

    /// <summary>
    /// Node role from the node's own <c>--mheard</c> list (firmware 4.40a): "R" = relay, "N" = plain node.
    /// Null until a <c>--mheard</c> answer containing this station was parsed.
    /// </summary>
    public string? NodeRole { get; set; }

    /// <summary>Bidirectional neighbour count (firmware 4.40a neighbour matrix, <c>nb=</c> in <c>--mheard</c>), null when unknown.</summary>
    public int? BidirNeighbours { get; set; }

    /// <summary>True when the station's <c>--mheard</c> row flagged it as a gateway (<c>gw=Y</c>).</summary>
    public bool MhGateway { get; set; }

    /// <summary>
    /// Full APRS position comment of the last beacon (operator text plus the raw MeshCom
    /// extension set). Only populated when the station was heard over KISS/TCP – ext-udp
    /// discards the comment. Null when never received.
    /// </summary>
    public string? AprsComment { get; set; }

    /// <summary>Hardware ID (from "hw_id" field).</summary>
    public int? HwId { get; set; }

    /// <summary>LoRa modulation ID of the station's node (from "lora_mod"), null when never reported.</summary>
    public int? LoraMod { get; set; }

    /// <summary>Remaining hop budget of the last frame heard from this station (from "max_hop").</summary>
    public int? MaxHop { get; set; }

    /// <summary>APRS symbol character of the last beacon (from "aprs_symbol").</summary>
    public string? AprsSymbol { get; set; }

    /// <summary>APRS symbol table character of the last beacon ("/" primary, "\\" alternate).</summary>
    public string? AprsSymbolGroup { get; set; }

    /// <summary>Firmware version string (e.g. "4.35p").</summary>
    public string? Firmware { get; set; }

    /// <summary>
    /// Full relay path of the last received packet (e.g. "OE1XAR-62,DL0VBK-12,DB0KH-11").
    /// Index 0 = originating station; subsequent entries = relay nodes.
    /// Null when the station was heard directly without any relay.
    /// </summary>
    public string? LastRelayPath { get; set; }

    /// <summary>Number of relay hops in the last received packet (0 = direct reception).</summary>
    public int HopCount { get; set; }

    /// <summary>
    /// Source type of the last received packet: <c>"lora"</c> (direct LoRa RF),
    /// <c>"udp"</c> (gateway / UDP bridge), or <c>"node"</c> (local node echo).
    /// </summary>
    public string? LastSrcType { get; set; }

    /// <summary>
    /// True once a direct (non-relayed) chat message or ACK has been received from this station.
    /// Used to draw a direct-link line on the map. Not set for passively heard beacons.
    /// </summary>
    public bool DirectLinkConfirmed { get; set; }

    /// <summary>
    /// Set to <c>true</c> when the station's callsign is found in the public MeshCom
    /// gateway list (https://meshcom.oevsv.at/gateways.html).
    /// Updated whenever <see cref="GatewayService"/> refreshes.
    /// </summary>
    public bool IsGateway { get; set; }

    /// <summary>
    /// Number of packets received via <see cref="LastRelayPath"/>.
    /// Resets to 1 whenever the relay path changes.
    /// Used to scale relay polyline thickness on the map.
    /// </summary>
    public int RelayPathCount { get; set; }

    /// <summary>Maximum number of distinct relay paths kept in <see cref="RelayPathHistory"/>.</summary>
    public const int MaxRelayPathHistory = 8;

    /// <summary>
    /// Recently observed relay paths with usage counters. Unlike <see cref="LastRelayPath"/>
    /// (newest packet only), this keeps alternating paths visible on the map instead of
    /// flip-flopping. Bounded to <see cref="MaxRelayPathHistory"/> entries;
    /// the least recently seen path is evicted first.
    /// Setter required so the persistence snapshot round-trips the history.
    /// </summary>
    public List<RelayPathStat> RelayPathHistory { get; set; } = [];

    // ── Telemetry (last received tele packet) ──────────────────────────────

    /// <summary>Last measured temperature in °C (Temp1 field of the tele packet).</summary>
    public double? Temp1 { get; set; }

    /// <summary>Last measured second temperature in °C (OneWire / outdoor probe, Temp2 field of the tele packet).</summary>
    public double? Temp2 { get; set; }

    /// <summary>Last measured relative humidity in %.</summary>
    public double? Humidity { get; set; }

    /// <summary>Last measured atmospheric pressure in hPa.</summary>
    public double? Pressure { get; set; }

    /// <summary>Last measured UV index (firmware >= 4.41a sends it in the tele JSON when the station has a UV sensor and <c>--uvtag on</c>).</summary>
    public double? Uv { get; set; }

    /// <summary>
    /// UTC timestamp of the last received telemetry packet.
    /// Used to display data freshness on the map.
    /// </summary>
    public DateTime? LastTelemetryTime { get; set; }
}

/// <summary>One observed relay path of a station with usage statistics.</summary>
public class RelayPathStat
{
    /// <summary>Relay path as received (e.g. "OE1XAR-62,DL0VBK-12"); index 0 = origin.</summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>Number of packets received via this path.</summary>
    public int Count { get; set; }

    /// <summary>UTC timestamp of the most recent packet via this path.</summary>
    public DateTime LastSeen { get; set; }
}
