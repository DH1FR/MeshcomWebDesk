using MeshcomWebDesk.Services;

namespace MeshcomWebDesk.Tests.Udp;

/// <summary>ext-UDP datagrams from the node, as <see cref="MeshcomUdpService.ParseMessage"/> turns them into messages.</summary>
public class UdpMessageParserTests
{
    private static Models.MeshcomMessage Parse(string json) =>
        MeshcomUdpService.ParseMessage(json) ?? throw new Xunit.Sdk.XunitException("message was not parsed: " + json);

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("{broken json")]
    [InlineData("{\"type\":\"msg\"}")]                                  // no src
    [InlineData("{\"type\":\"msg\",\"src\":\"DL1ABC\"}")]                // msg without dst/msg
    [InlineData("{\"type\":\"unknown\",\"src\":\"DL1ABC\"}")]           // ignored type
    public void Unusable_input_returns_null(string raw)
    {
        Assert.Null(MeshcomUdpService.ParseMessage(raw));
    }

    [Fact]
    public void Plain_message_is_parsed()
    {
        var m = Parse("""{"type":"msg","src":"DL2BBB-2","dst":"*","msg":"Hello","rssi":-95,"snr":6.5}""");

        Assert.Equal("DL2BBB-2", m.From);
        Assert.Equal("*", m.To);
        Assert.Equal("Hello", m.Text);
        Assert.Equal(-95, m.Rssi);
        Assert.Equal(6.5, m.Snr);
        Assert.Null(m.RelayPath);
        Assert.False(m.IsPositionBeacon);
        Assert.False(m.IsTelemetry);
        Assert.False(m.IsAck);
    }

    [Fact]
    public void Relay_path_in_src_gives_origin_as_sender_and_keeps_the_path()
    {
        var m = Parse("""{"type":"msg","src":"OE1XAR-62,DB0TAW-13,DL1ABC-1","dst":"*","msg":"x"}""");

        Assert.Equal("OE1XAR-62", m.From);
        Assert.Equal("OE1XAR-62,DB0TAW-13,DL1ABC-1", m.RelayPath);
    }

    [Fact]
    public void Via_routing_in_dst_keeps_the_last_callsign_as_destination()
    {
        var m = Parse("""{"type":"msg","src":"DL1ABC-1","dst":"DB0FRI-12,DH1FR-2","msg":"x"}""");

        Assert.Equal("DH1FR-2", m.To);
        Assert.Equal("DB0FRI-12,DH1FR-2", m.ViaPath);
    }

    [Fact]
    public void Sequence_number_is_split_off_the_text()
    {
        var m = Parse("""{"type":"msg","src":"DL1ABC-1","dst":"DH1FR-2","msg":"Hallo{123"}""");

        Assert.Equal("Hallo", m.Text);
        Assert.Equal("123", m.SequenceNumber);
    }

    [Theory]
    [InlineData("ack187", "187")]
    [InlineData("DL3DCW-12:ack881", "881")]
    public void Ack_messages_are_detected(string text, string seq)
    {
        var m = Parse($$"""{"type":"msg","src":"DL1ABC-1","dst":"*","msg":"{{text}}"}""");

        Assert.True(m.IsAck);
        Assert.Equal(seq, m.SequenceNumber);
    }

    [Fact]
    public void Inline_ack_overrides_destination_with_the_target_from_the_text()
    {
        var m = Parse("""{"type":"msg","src":"DL1ABC-1","dst":"*","msg":"DL3DCW-12:ack881"}""");
        Assert.Equal("DL3DCW-12", m.To);
    }

    [Fact]
    public void Time_sync_broadcast_is_flagged()
    {
        var m = Parse("""{"type":"msg","src":"OE1XAR-62","dst":"*","msg":"{CET}2026-04-07 18:11:58"}""");
        Assert.True(m.IsTimeSync);
    }

    [Fact]
    public void Position_uses_direction_fields_and_converts_feet_to_metres()
    {
        var m = Parse("""{"type":"pos","src":"DL1AAA-1","lat":51.05,"lat_dir":"S","long":9.55,"long_dir":"W","alt":1000}""");

        Assert.True(m.IsPositionBeacon);
        Assert.Equal(-51.05, m.Latitude);
        Assert.Equal(-9.55, m.Longitude);
        Assert.Equal(305, m.Altitude);   // 1000 ft
    }

    [Fact]
    public void Position_accepts_lon_without_direction()
    {
        var m = Parse("""{"type":"pos","src":"DL1AAA-1","lat":51.05,"lon":9.55}""");
        Assert.Equal(9.55, m.Longitude);
    }

    [Fact]
    public void Null_island_means_no_gps_fix()
    {
        var m = Parse("""{"type":"pos","src":"DL1AAA-1","lat":0,"long":0,"alt":100}""");

        Assert.Null(m.Latitude);
        Assert.Null(m.Longitude);
        Assert.Null(m.Altitude);
    }

    [Fact]
    public void Positive_or_zero_rssi_is_treated_as_unset()
    {
        Assert.Null(Parse("""{"type":"msg","src":"A","dst":"*","msg":"x","rssi":0}""").Rssi);
        Assert.Null(Parse("""{"type":"msg","src":"A","dst":"*","msg":"x","rssi":12}""").Rssi);
    }

    [Fact]
    public void Node_packets_carry_no_radio_values()
    {
        var m = Parse("""{"type":"msg","src":"DH1FR-2","dst":"*","msg":"x","src_type":"node","rssi":-50,"snr":3}""");

        Assert.Equal("node", m.SrcType);
        Assert.Null(m.Rssi);
        Assert.Null(m.Snr);
    }

    [Fact]
    public void Src_type_defaults_to_lora()
    {
        Assert.Equal("lora", Parse("""{"type":"msg","src":"A","dst":"*","msg":"x"}""").SrcType);
    }

    [Theory]
    [InlineData("""{"type":"msg","src":"A","dst":"*","msg":"x","hw_id":43}""", 43)]
    [InlineData("""{"type":"msg","src":"A","dst":"*","msg":"x","hw_id":"43"}""", 43)]
    public void Hardware_id_may_be_number_or_string(string json, int expected)
    {
        Assert.Equal(expected, Parse(json).HwId);
    }

    [Fact]
    public void Battery_is_read_from_batt()
    {
        Assert.Equal(77, Parse("""{"type":"pos","src":"A","lat":50.0,"long":9.0,"batt":77}""").Battery);
    }

    // ── telemetry ────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Telemetry_values_are_read()
    {
        var m = Parse("""{"type":"tele","src":"DL1AAA-1","temp1":21.5,"temp2":18.0,"hum":60,"qnh":1013.2,"uv":3.5}""");

        Assert.True(m.IsTelemetry);
        Assert.Equal(21.5, m.Temp1);
        Assert.Equal(18.0, m.Temp2);
        Assert.Equal(60, m.Humidity);
        Assert.Equal(1013.2, m.Pressure);
        Assert.Equal(3.5, m.Uv);
    }

    [Fact]
    public void Telemetry_zero_means_no_sensor()
    {
        var m = Parse("""{"type":"tele","src":"DL1AAA-1","temp1":0,"temp2":0,"hum":0}""");

        Assert.Null(m.Temp1);
        Assert.Null(m.Temp2);
        Assert.Null(m.Humidity);
    }

    [Fact]
    public void Uv_zero_is_a_valid_reading_but_above_20_is_not()
    {
        Assert.Equal(0.0, Parse("""{"type":"tele","src":"A","uv":0}""").Uv);
        Assert.Null(Parse("""{"type":"tele","src":"A","uv":42}""").Uv);
    }

    [Fact]
    public void Qfe_is_a_height_for_heard_lora_stations_and_must_not_become_pressure()
    {
        // firmware bug: for src_type "lora" "qfe" carries the barometric altitude in metres
        var lora = Parse("""{"type":"tele","src":"A","src_type":"lora","qfe":123.0}""");
        Assert.Null(lora.Pressure);

        var node = Parse("""{"type":"tele","src":"A","src_type":"node","qfe":1005.5}""");
        Assert.Equal(1005.5, node.Pressure);
    }

    [Fact]
    public void Implausible_qnh_is_ignored()
    {
        Assert.Null(Parse("""{"type":"tele","src":"A","qnh":12.0}""").Pressure);
    }

    // ── delivery status ──────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Json_ack_datagram_without_src_is_accepted()
    {
        var m = MeshcomUdpService.ParseMessage("""{"type":"ack","msg_id":"AB12CD34","status":1}""");

        Assert.NotNull(m);
        Assert.True(m.IsJsonAck);
        Assert.Equal("AB12CD34", m.MsgId);
    }

    [Fact]
    public void Ext_wrapper_with_length_suffix_is_unwrapped()
    {
        var m = MeshcomUdpService.ParseMessage("""[EXT] Out: {"type":"msg","src":"DL1ABC-1","dst":"*","msg":"Len: 5 ok"} Len: 61""");

        Assert.NotNull(m);
        Assert.Equal("DL1ABC-1", m.From);
        Assert.Equal("Len: 5 ok", m.Text);   // only the LAST " Len: " is the suffix
    }
}
