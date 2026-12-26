using MeshcomWebDesk.Helpers;

namespace MeshcomWebDesk.Tests.Helpers;

public class MeshLogClassifierTests
{
    [Theory]
    [InlineData("~1 12.345 17 I rx.pkt via=lora len=40 rssi=-110 snr=5", "lora-rx-pkt", "rx.pkt")]
    [InlineData("~1 12.345 18 I tx.pkt via=lora len=40", "lora-tx", "tx.pkt")]
    [InlineData("~1 0.007 1 D rx.drop why=short len=3", "lora-aprs-err", "rx.drop")]
    [InlineData("~1 3.000 2 D rx.dedup what=dup msg=0A1B2C3D slot=4", "lora-dim", "rx.dedup")]
    [InlineData("~1 3.000 3 D rx.dedup what=new msg=0A1B2C3D", "lora-dbg-rx", "rx.dedup")]
    [InlineData("~1 3.000 4 D tx.gate qlen=1 cad_attempt=0", "lora-dbg-tx", "tx.gate")]
    [InlineData("~1 3.000 5 I relay.queue res=tx msg=0A1B2C3D", "lora-dbg-relay", "relay.queue")]
    [InlineData("~1 3.000 6 W rx.drop why=crc rssi=-120", "lora-warn", "rx.drop")]
    [InlineData("~1 3.000 7 E tx.fail why=start rc=-1", "lora-err", "tx.fail")]
    [InlineData("~1 3.000 8 I wifi.state to=assoc", "", "wifi.state")]
    public void Structured_lines_get_a_colour_by_level_and_event(string line, string css, string ev)
    {
        Assert.Equal((css, ev), MeshLogClassifier.Classify(line));
    }

    [Theory]
    [InlineData("")]
    [InlineData("[MC-DBG] RX_DEDUP new")]
    [InlineData("...IP address   : 192.168.1.5")]
    [InlineData("~1 KB free")]
    public void Other_lines_are_left_to_the_old_rules(string line)
    {
        Assert.Null(MeshLogClassifier.Classify(line));
    }
}
