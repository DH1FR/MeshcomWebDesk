using System.Text.RegularExpressions;

namespace MeshcomWebDesk.Helpers;

/// <summary>
/// Colours the structured console log of firmware 4.41a.12.24 and newer:
/// <c>~1 &lt;uptime&gt; &lt;number&gt; &lt;level E|W|I|D&gt; &lt;area&gt;.&lt;event&gt; name=value …</c>.
/// Older firmware prints tags like <c>[MC-DBG]</c>; the console page handles those itself.
/// </summary>
public static partial class MeshLogClassifier
{
    [GeneratedRegex(@"^~1 \d+\.\d{3} \d+ (?<level>[EWID]) (?<event>(?<area>[a-z0-9_]+)\.[a-z0-9_]+)(?<rest>.*)$", RegexOptions.Singleline)]
    private static partial Regex LinePattern();

    /// <summary>Returns the CSS class and the event name, or null when the line is not in this format.</summary>
    public static (string Css, string Event)? Classify(string line)
    {
        var m = LinePattern().Match(line);
        if (!m.Success) return null;

        var ev = m.Groups["event"].Value;
        var css = m.Groups["level"].Value switch
        {
            "E" => "lora-err",
            "W" => "lora-warn",
            _ => ev switch
            {
                "rx.pkt" => "lora-rx-pkt",
                "rx.drop" => "lora-aprs-err",
                "rx.dedup" => m.Groups["rest"].Value.StartsWith(" what=dup", StringComparison.Ordinal) ? "lora-dim" : "lora-dbg-rx",
                "tx.pkt" or "tx.start" => "lora-tx",
                "msg.ack" => "lora-dbg-ack",
                "radio.util" => "lora-util",
                "radio.cad" => "lora-dbg-rx",
                "radio.csma" => "lora-dbg-tx",
                "ring.stat" => "lora-hwm",
                _ => m.Groups["area"].Value switch
                {
                    "rx" => "lora-dbg-rx",
                    "tx" => "lora-dbg-tx",
                    "ring" => "lora-dbg-ring",
                    "relay" => "lora-dbg-relay",
                    "radio" => "lora-dbg",
                    _ => ""
                }
            }
        };
        return (css, ev);
    }
}
