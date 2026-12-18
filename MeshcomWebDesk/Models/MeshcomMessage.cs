namespace MeshcomWebDesk.Models;

public class MeshcomMessage
{
    public DateTime Timestamp { get; set; } = DateTime.Now;

    /// <summary>
    /// Id des NodeProfile, von dem diese Nachricht empfangen wurde (bzw. über den sie gesendet wurde).
    /// Null = Legacy-Single-Node-Modus.
    /// </summary>
    public Guid? NodeId { get; set; }

    /// <summary>Sender callsign (first hop only).</summary>
    public string From { get; set; } = string.Empty;

    /// <summary>Destination callsign, group name, or "*" for broadcast.</summary>
    public string To { get; set; } = string.Empty;

    /// <summary>Message text content.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>True if this message was sent by us.</summary>
    public bool IsOutgoing { get; set; }

    /// <summary>
    /// True when this incoming group message addresses one of our callsigns ("@DH1FR-4", see
    /// <see cref="MeshcomWebDesk.Helpers.MentionHelper"/>). Marks the row in the chat. Set only when the message
    /// arrives and cleared when the tab is left; never persisted, so old messages are never re-evaluated.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool MentionedUs { get; set; }

    /// <summary>Raw UDP data as received.</summary>
    public string RawData { get; set; } = string.Empty;

    /// <summary>
    /// Returns the conversation partner (the other side).
    /// For outgoing messages this is the destination, for incoming the sender.
    /// </summary>
    public string ConversationPartner => IsOutgoing ? To : From;

    /// <summary>RSSI in dBm from the LoRa layer, if present in the received JSON.</summary>
    public int? Rssi { get; set; }

    /// <summary>SNR in dB from the LoRa layer, if present in the received JSON.</summary>
    public double? Snr { get; set; }

    /// <summary>GPS latitude in decimal degrees, if provided by the sending station.</summary>
    public double? Latitude { get; set; }

    /// <summary>GPS longitude in decimal degrees, if provided by the sending station.</summary>
    public double? Longitude { get; set; }

    /// <summary>Altitude in metres above sea level, if provided by the sending station.</summary>
    public int? Altitude { get; set; }

    /// <summary>True when this packet is a pure position beacon (type "pos") with no chat text.</summary>
    public bool IsPositionBeacon { get; set; }

    /// <summary>True when this packet is a telemetry message (type "tele").</summary>
    public bool IsTelemetry { get; set; }

    /// <summary>
    /// True when this is an APRS-style message acknowledgement (text matches "&lt;call&gt; :ack&lt;id&gt;").
    /// ACKs are shown in the monitor only and do not open or update a chat tab.
    /// </summary>
    public bool IsAck { get; set; }

    /// <summary>
    /// True when this is a store-and-forward custody notice (text "&lt;call&gt; :sto&lt;id&gt; &lt;target&gt;", firmware 4.40a):
    /// a mailbox node holds the DM for an unreachable station. Shown in the monitor only; marks the
    /// outgoing message as <see cref="HeldBy"/> that mailbox instead of delivered.
    /// </summary>
    public bool IsHoldNotice { get; set; }

    /// <summary>Callsign of the mailbox node that took custody of this outgoing DM (null = none reported).</summary>
    public string? HeldBy { get; set; }

    /// <summary>
    /// True when this is the node's JSON delivery-status datagram (<c>{"type":"ack","msg_id":…,"status":…}</c>,
    /// firmware 4.40a). Carries no text; <see cref="MsgId"/> names the outgoing message and
    /// <see cref="AckStatus"/> says what happened to it.
    /// </summary>
    public bool IsJsonAck { get; set; }

    /// <summary>
    /// Status of a <see cref="IsJsonAck"/> datagram: 0 = heard by a neighbour node, 1 = gateway/server,
    /// 2 = peer (destination) ACK, 3 = failed (retransmit ladder gave up), 4 = held by a store node.
    /// </summary>
    public int? AckStatus { get; set; }

    /// <summary>True when the node reported that it gave up delivering this outgoing DM (JSON ack status 3).</summary>
    public bool DeliveryFailed { get; set; }

    /// <summary>LoRa modulation ID of the originating node (low nibble of <c>lora_mod</c>), null when not sent.</summary>
    public int? LoraMod { get; set; }

    /// <summary>Remaining hop budget carried by this copy of the frame (<c>max_hop</c>), null when not sent.</summary>
    public int? MaxHop { get; set; }

    /// <summary>APRS symbol character (<c>aprs_symbol</c>) of a position beacon, null when not sent.</summary>
    public string? AprsSymbol { get; set; }

    /// <summary>APRS symbol table/group character (<c>aprs_symbol_group</c>, "/" or "\\"), null when not sent.</summary>
    public string? AprsSymbolGroup { get; set; }

    /// <summary>True if the message is a broadcast (destination "*" or "CQCQCQ").</summary>
    public bool IsBroadcast =>
        string.Equals(To, "*", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(To, "CQCQCQ", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Unique message ID from the JSON "msg_id" field (hex string, e.g. "69C84664").
    /// Primary key for deduplication.
    /// </summary>
    public string? MsgId { get; set; }

    /// <summary>
    /// Sequence number extracted from the trailing {NNN} marker in message text.
    /// Used to match node echoes and incoming ACKs.
    /// </summary>
    public string? SequenceNumber { get; set; }

    /// <summary>True once a delivery ACK for this outgoing message has been received.</summary>
    public bool IsAcknowledged { get; set; }

    /// <summary>
    /// Round-trip time between sending this outgoing message and receiving the first delivery ACK
    /// (LoRa or gateway) for it. Set once and never overwritten by a later, second ACK.
    /// </summary>
    public TimeSpan? AckRoundTrip { get; set; }

    /// <summary>
    /// True once the local node echoed back the outgoing message (src_type:"node"),
    /// confirming the UDP packet was received and processed by the node.
    /// Null = monitoring not yet timed out, False = timeout elapsed without echo.
    /// </summary>
    public bool? NodeEchoReceived { get; set; }

    /// <summary>True when at least one ACK was received directly over LoRa.</summary>
    public bool IsLoraDelivered { get; set; }

    /// <summary>
    /// True when at least one ACK was received via the MeshCom Gateway/Server (src_type "udp").
    /// </summary>
    public bool IsGatewayDelivered { get; set; }

    /// <summary>
    /// Full relay path from the "src" field (e.g. "OE1XAR-62,DB0TAW-13,DB0KH-11").
    /// Null when no relay occurred.
    /// </summary>
    public string? RelayPath { get; set; }

    /// <summary>
    /// Full via-routing path from the "dst" field when newer firmware reports it
    /// (e.g. "DB0FRI-12,DH1FR-2"). The last entry is the final destination, already
    /// stored alone in <see cref="To"/>. Null when no via-routing was reported.
    /// </summary>
    public string? ViaPath { get; set; }

    /// <summary>Source type from the JSON "src_type" field: "lora", "udp", or "node".</summary>
    public string? SrcType { get; set; }

    /// <summary>True when src_type is "node" – the local hardware node relayed this packet via UDP.</summary>
    public bool IsNodePacket => string.Equals(SrcType, "node", StringComparison.OrdinalIgnoreCase);

    /// <summary>Hardware ID from the JSON "hw_id" field.</summary>
    public int? HwId { get; set; }

    /// <summary>Battery level in percent from the JSON "batt" field.</summary>
    public int? Battery { get; set; }

    /// <summary>Firmware version string (e.g. "4.35p") built from "firmware" + "fw_sub".</summary>
    public string? Firmware { get; set; }

    /// <summary>
    /// True when the broadcast text is a MeshCom network time-sync packet,
    /// e.g. "{CET}2026-04-07 18:11:58". These are routed to the monitor only.
    /// </summary>
    public bool IsTimeSync { get; set; }

    // ── Telemetry fields (type:"tele") ──────────────────────────────────────
    public double? Temp1    { get; set; }
    public double? Temp2    { get; set; }
    public double? Humidity { get; set; }
    public double? Pressure { get; set; }  // hPa; qnh preferred, qfe only for src_type "node" (see MeshcomUdpService)
    public double? Uv       { get; set; }  // UV index (firmware >= 4.41a, tele key "uv", only when the station measures it)

    // ── KISS/TCP transport extras (only the KISS RX path fills these) ────────

    /// <summary>
    /// Full APRS position comment as received over KISS (everything after the symbol),
    /// e.g. "Ralf, F34, AVSK#MeshComWebDesk/B=100/A=000827/N9/P=1016.7/H=56.0/T=23.3/R=262;2626;".
    /// EXTUDP "pos" packets do not carry this. Null for non-KISS or non-position frames.
    /// </summary>
    public string? AprsComment { get; set; }

    /// <summary>
    /// Digipeater path from the AX.25 address field of a KISS data frame
    /// ("RELAY1,RELAY2"), i.e. the mesh relays that forwarded the packet. Null when
    /// heard directly or not via KISS. For KISS frames this is also mirrored into
    /// <see cref="RelayPath"/> (prefixed with the origin call) so the MH list / map work.
    /// </summary>
    public string? DigipeaterPath { get; set; }

    /// <summary>Neighbour count from the "/N" APRS comment extension. Null when absent.</summary>
    public int? NeighbourCount { get; set; }

    /// <summary>Relay-node list from the "/R=" APRS comment extension (verbatim, e.g. "262;2626;26269;9;").</summary>
    public string? RelayNodeList { get; set; }

    /// <summary>
    /// For an outgoing message injected over KISS: the node's TX-result (KISS type 0xF0,
    /// firmware v1.2+). Null for EXTUDP sends or while still awaiting the result.
    /// </summary>
    public KissTxResult? TxResult { get; set; }

    /// <summary>
    /// Round-trip time between sending a "ping" and receiving the partner's "Pong!" reply.
    /// Set only on the incoming Pong message when a matching outgoing ping is still pending.
    /// </summary>
    public TimeSpan? PingRoundTrip { get; set; }

    /// <summary>
    /// The ACK round-trip time already measured on the outgoing ping (see <see cref="AckRoundTrip"/>),
    /// copied onto the incoming Pong reply so both times can be shown together. Null if the ACK
    /// had not arrived yet when the Pong was received.
    /// </summary>
    public TimeSpan? PingAckRoundTrip { get; set; }
}
