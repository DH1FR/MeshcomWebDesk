using MeshcomWebDesk.Services.Kiss;

namespace MeshcomWebDesk.Tests.Kiss;

public class KissFramingTests
{
    [Fact]
    public void Frame_wraps_type_and_payload_in_FEND()
    {
        var f = KissFraming.Frame(KissFraming.TypeData, [0x01, 0x02]);
        Assert.Equal(new byte[] { 0xC0, 0x00, 0x01, 0x02, 0xC0 }, f);
    }

    [Fact]
    public void Frame_escapes_FEND_and_FESC_in_payload()
    {
        var f = KissFraming.Frame(KissFraming.TypeData, [0xC0, 0xDB]);
        Assert.Equal(new byte[] { 0xC0, 0x00, 0xDB, 0xDC, 0xDB, 0xDD, 0xC0 }, f);
    }

    [Fact]
    public void Deframer_roundtrips_payload_with_special_bytes()
    {
        byte[] payload = [0x00, 0xC0, 0xDB, 0xDC, 0xDD, 0x41, 0xC0];
        var frames = new KissDeframer().Push(KissFraming.Frame(KissFraming.TypeData, payload));

        var frame = Assert.Single(frames);
        Assert.Equal(KissFraming.TypeData, frame[0]);
        Assert.Equal(payload, frame[1..]);
    }

    [Fact]
    public void Deframer_returns_two_frames_from_one_read()
    {
        var a = KissFraming.Frame(KissFraming.TypeData, [1]);
        var b = KissFraming.Frame(KissFraming.TypeRxMeta, [2, 3]);
        var frames = new KissDeframer().Push([.. a, .. b]);

        Assert.Equal(2, frames.Count);
        Assert.Equal(new byte[] { 0x00, 1 }, frames[0]);
        Assert.Equal(new byte[] { 0x10, 2, 3 }, frames[1]);
    }

    [Fact]
    public void Deframer_keeps_a_partial_frame_between_reads()
    {
        var d = new KissDeframer();
        var full = KissFraming.Frame(KissFraming.TypeData, [0xC0, 7, 8]);

        // split in the middle of the escape sequence
        Assert.Empty(d.Push(full[..4]));
        var frames = d.Push(full[4..]);

        var frame = Assert.Single(frames);
        Assert.Equal(new byte[] { 0x00, 0xC0, 7, 8 }, frame);
    }

    [Fact]
    public void Deframer_skips_consecutive_FENDs_and_empty_frames()
    {
        var frames = new KissDeframer().Push([0xC0, 0xC0, 0xC0, 0x00, 5, 0xC0, 0xC0]);
        Assert.Equal(new byte[] { 0x00, 5 }, Assert.Single(frames));
    }

    [Fact]
    public void Deframer_does_not_return_an_unterminated_frame()
    {
        Assert.Empty(new KissDeframer().Push([0xC0, 0x00, 1, 2, 3]));
    }

    [Fact]
    public void Deframer_resets_escape_state_at_FEND()
    {
        // FESC directly before FEND must not corrupt the next frame
        // the first frame ends early (only its type byte), the next one must come out intact
        var frames = new KissDeframer().Push([0xC0, 0x00, 0xDB, 0xC0, 0x00, 9, 0xC0]);
        Assert.Equal(2, frames.Count);
        Assert.Equal(new byte[] { 0x00, 9 }, frames[1]);
    }
}
