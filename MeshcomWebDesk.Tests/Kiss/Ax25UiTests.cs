using System.Text;
using MeshcomWebDesk.Services.Kiss;

namespace MeshcomWebDesk.Tests.Kiss;

public class Ax25UiTests
{
    [Fact]
    public void Encode_then_decode_roundtrips_addresses_and_info()
    {
        var bytes = Ax25Ui.Encode("APRS", "DH1FR-2", "!4805.00N/01130.00E#hello");
        Assert.NotNull(bytes);

        var f = Ax25Ui.Decode(bytes);
        Assert.NotNull(f);
        Assert.Equal("APRS", f.Dest);
        Assert.Equal("DH1FR-2", f.Src);
        Assert.Empty(f.Digipeaters);
        Assert.Equal("!4805.00N/01130.00E#hello", f.Info);
    }

    [Fact]
    public void Decode_keeps_utf8_text_with_umlauts_and_emoji()
    {
        var bytes = Ax25Ui.Encode("APRS", "DL1ABC", "Grüße 😀")!;
        Assert.Equal("Grüße 😀", Ax25Ui.Decode(bytes)!.Info);
    }

    [Fact]
    public void Decode_falls_back_to_latin1_for_classic_aprs_software()
    {
        // build a valid frame, then replace the info bytes by Latin-1 "Grüße" (invalid UTF-8)
        var head = Ax25Ui.Encode("APRS", "DL1ABC", "")!;
        byte[] frame = [.. head, .. Encoding.Latin1.GetBytes("Grüße")];

        Assert.Equal("Grüße", Ax25Ui.Decode(frame)!.Info);
    }

    [Fact]
    public void Decode_returns_null_for_too_short_input()
    {
        Assert.Null(Ax25Ui.Decode(new byte[10]));
    }

    [Fact]
    public void Decode_returns_null_when_control_or_pid_is_not_UI()
    {
        var bytes = Ax25Ui.Encode("APRS", "DL1ABC", "x")!;
        bytes[14] = 0x13;   // control byte
        Assert.Null(Ax25Ui.Decode(bytes));
    }

    [Fact]
    public void Decode_returns_null_when_address_field_is_not_terminated()
    {
        var bytes = Ax25Ui.Encode("APRS", "DL1ABC", "x")!;
        bytes[13] &= 0xFE;  // clear the "last address" bit of the source
        Assert.Null(Ax25Ui.Decode(bytes));
    }

    [Theory]
    [InlineData("DH1FR", true)]
    [InlineData("DH1FR-15", true)]
    [InlineData("OE1ABC-0", true)]
    [InlineData("DH1FRAB", false)]    // base call longer than 6
    [InlineData("DH1FR-16", false)]   // SSID out of range
    public void CanEncodeAddress_checks_length_and_ssid(string call, bool expected)
    {
        Assert.Equal(expected, Ax25Ui.CanEncodeAddress(call));
    }

    [Fact]
    public void Encode_returns_null_for_an_address_that_does_not_fit()
    {
        Assert.Null(Ax25Ui.Encode("APRS", "TOOLONGCALL-1", "x"));
    }
}
