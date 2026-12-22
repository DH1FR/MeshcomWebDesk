using MeshcomWebDesk.Services.Kiss;

namespace MeshcomWebDesk.Tests.Kiss;

public class AprsInfoTests
{
    [Theory]
    [InlineData("")]
    [InlineData("garbage")]
    [InlineData(">status text")]
    public void Unknown_info_is_reported_as_unknown(string info)
    {
        Assert.Equal(AprsInfoKind.Unknown, AprsInfo.Parse(info).Kind);
    }

    [Fact]
    public void Position_is_parsed_with_hemispheres()
    {
        var r = AprsInfo.Parse("!4805.00N/01130.00E#MeshCom");

        Assert.Equal(AprsInfoKind.Position, r.Kind);
        Assert.Equal(48.0 + 5.0 / 60, r.Position!.Lat, 6);
        Assert.Equal(11.0 + 30.0 / 60, r.Position.Lon, 6);
        Assert.Equal('/', r.Position.SymbolTable);
        Assert.Equal('#', r.Position.SymbolCode);
        Assert.Equal("MeshCom", r.Position.Comment);
    }

    [Fact]
    public void South_and_west_give_negative_coordinates()
    {
        var r = AprsInfo.Parse("=3345.00S\\15112.00W-");
        Assert.True(r.Position!.Lat < 0);
        Assert.True(r.Position.Lon < 0);
    }

    [Fact]
    public void Position_with_unknown_symbol_table_is_rejected()
    {
        Assert.Equal(AprsInfoKind.Unknown, AprsInfo.Parse("!4805.00NX01130.00E#").Kind);
    }

    [Fact]
    public void Position_with_timestamp_is_parsed()
    {
        var r = AprsInfo.Parse("@092345z4805.00N/01130.00E#");
        Assert.Equal(AprsInfoKind.Position, r.Kind);
        Assert.Equal(48.0 + 5.0 / 60, r.Position!.Lat, 6);
    }

    [Fact]
    public void Comment_extensions_are_extracted()
    {
        var r = AprsInfo.Parse("!4805.00N/01130.00E#/B=87 /A=1000 /N5 /P=1013.2 /H=55.5 /T=21.5 /O=18.0 /S=3.5 /R=1;2;3");

        Assert.Equal(87, r.BatteryPercent);
        Assert.Equal(305, r.AltitudeMeters);                 // 1000 ft → 305 m
        Assert.Equal(5, r.NeighbourCount);
        Assert.Equal(1013.2, r.Pressure);
        Assert.Equal(55.5, r.Humidity);
        Assert.Equal(21.5, r.Temperature);
        Assert.Equal(18.0, r.Temperature2);
        Assert.Equal(3.5, r.UvIndex);
        Assert.Equal("1;2;3", r.RelayNodeList);
    }

    [Fact]
    public void Battery_is_clamped_to_100()
    {
        Assert.Equal(100, AprsInfo.Parse("!4805.00N/01130.00E#/B=250").BatteryPercent);
    }

    [Fact]
    public void Second_temperature_of_zero_means_no_probe()
    {
        Assert.Null(AprsInfo.Parse("!4805.00N/01130.00E#/O=0.0").Temperature2);
    }

    [Theory]
    [InlineData("/S=0", 0.0)]        // night: 0 is a valid reading
    [InlineData("/S=20", 20.0)]
    public void Uv_index_accepts_the_firmware_range(string ext, double expected)
    {
        Assert.Equal(expected, AprsInfo.Parse("!4805.00N/01130.00E#" + ext).UvIndex);
    }

    [Fact]
    public void Uv_index_above_20_is_ignored()
    {
        Assert.Null(AprsInfo.Parse("!4805.00N/01130.00E#/S=99").UvIndex);
    }

    [Fact]
    public void Text_message_is_parsed_with_sequence_number()
    {
        var r = AprsInfo.Parse(":DL1ABC-1 :Hello there{123");

        Assert.Equal(AprsInfoKind.Message, r.Kind);
        Assert.Equal("DL1ABC-1", r.Message!.Addressee);
        Assert.Equal("Hello there", r.Message.Text);
        Assert.Equal("123", r.Message.SequenceNumber);
        Assert.False(r.Message.IsAck);
    }

    [Fact]
    public void Bare_ack_is_recognised()
    {
        var m = AprsInfo.Parse(":DL1ABC-1 :ack220").Message!;
        Assert.True(m.IsAck);
        Assert.Equal("220", m.SequenceNumber);
        Assert.Equal("DL1ABC-1", m.Addressee);
    }

    [Fact]
    public void Inline_meshcom_ack_takes_the_target_from_the_text()
    {
        var m = AprsInfo.Parse(":20       :DH1FR-1 :ack220").Message!;
        Assert.True(m.IsAck);
        Assert.Equal("DH1FR-1", m.Addressee);
        Assert.Equal("220", m.SequenceNumber);
    }

    [Fact]
    public void Message_that_is_too_short_is_unknown()
    {
        Assert.Equal(AprsInfoKind.Unknown, AprsInfo.Parse(":DL1ABC").Kind);
    }
}
