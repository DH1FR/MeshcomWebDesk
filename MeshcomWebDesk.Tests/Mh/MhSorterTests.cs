using MeshcomWebDesk.Helpers;
using MeshcomWebDesk.Models;

namespace MeshcomWebDesk.Tests.Mh;

public class MhSorterTests
{
    private static readonly DateTime T0 = new(2026, 12, 22, 12, 0, 0);

    private static HeardStation St(string call, int hops = 0, string? src = "lora", int minutesAgo = 0) => new()
    {
        Callsign = call, HopCount = hops, LastSrcType = src, LastHeard = T0.AddMinutes(-minutesAgo),
    };

    private static string[] Sort(IEnumerable<HeardStation> list, string column, bool asc,
        Func<HeardStation, double?>? distance = null, Func<HeardStation, string>? name = null) =>
        MhSorter.Apply(list, column, asc, distance ?? (_ => null), name ?? (s => s.Callsign))
            .Select(s => s.Callsign).ToArray();

    // ── hop column (#37) ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Hops_ascending_puts_local_then_direct_then_gateway_then_relayed_by_hop_count()
    {
        var list = new[]
        {
            St("RELAY2", hops: 2),
            St("GATEWAY", src: "udp"),
            St("DIRECT",  src: "lora"),
            St("LOCAL",   src: "node"),
            St("RELAY1", hops: 1),
        };

        Assert.Equal(["LOCAL", "DIRECT", "GATEWAY", "RELAY1", "RELAY2"], Sort(list, "HopCount", asc: true));
    }

    [Fact]
    public void Hops_descending_is_the_reverse_order()
    {
        var list = new[] { St("LOCAL", src: "node"), St("DIRECT"), St("GATEWAY", src: "udp"), St("RELAY1", hops: 1) };

        Assert.Equal(["RELAY1", "GATEWAY", "DIRECT", "LOCAL"], Sort(list, "HopCount", asc: false));
    }

    [Fact]
    public void Stations_with_the_same_hop_rank_are_ordered_by_last_heard_newest_first()
    {
        var list = new[]
        {
            St("OLD",    src: "lora", minutesAgo: 30),
            St("NEWEST", src: "lora", minutesAgo: 1),
            St("MIDDLE", src: "lora", minutesAgo: 10),
        };

        Assert.Equal(["NEWEST", "MIDDLE", "OLD"], Sort(list, "HopCount", asc: true));
    }

    [Theory]
    [InlineData(0, "node", 0)]
    [InlineData(0, null, 0)]
    [InlineData(0, "lora", 1)]
    [InlineData(0, "udp", 2)]
    [InlineData(1, "lora", 3)]
    [InlineData(3, "udp", 5)]     // a relayed station ranks by its hops, whatever the source type
    public void HopSortKey_follows_the_icons_of_the_hop_column(int hops, string? src, int expected)
    {
        Assert.Equal(expected, MhSorter.HopSortKey(St("X", hops, src)));
    }

    // ── other columns ────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Default_column_sorts_by_last_heard()
    {
        var list = new[] { St("B", minutesAgo: 20), St("A", minutesAgo: 5), St("C", minutesAgo: 60) };

        Assert.Equal(["A", "B", "C"], Sort(list, "LastHeard", asc: false));
        Assert.Equal(["C", "B", "A"], Sort(list, "LastHeard", asc: true));
        Assert.Equal(["A", "B", "C"], Sort(list, "some-unknown-column", asc: false));
    }

    [Fact]
    public void Callsign_sorts_alphabetically()
    {
        var list = new[] { St("DL2"), St("DB0"), St("OE1") };

        Assert.Equal(["DB0", "DL2", "OE1"], Sort(list, "Callsign", asc: true));
        Assert.Equal(["OE1", "DL2", "DB0"], Sort(list, "Callsign", asc: false));
    }

    [Fact]
    public void Message_count_sorts_numerically()
    {
        var list = new[]
        {
            new HeardStation { Callsign = "A", MessageCount = 9 },
            new HeardStation { Callsign = "B", MessageCount = 10 },
            new HeardStation { Callsign = "C", MessageCount = 2 },
        };

        Assert.Equal(["C", "A", "B"], Sort(list, "MessageCount", asc: true));
    }

    [Fact]
    public void Signal_columns_put_stations_without_a_value_first_ascending_and_last_descending()
    {
        var list = new[]
        {
            new HeardStation { Callsign = "NONE" },
            new HeardStation { Callsign = "WEAK", LastRssi = -120, LastSnr = -10 },
            new HeardStation { Callsign = "GOOD", LastRssi = -80,  LastSnr = 8 },
        };

        Assert.Equal(["NONE", "WEAK", "GOOD"], Sort(list, "Rssi", asc: true));
        Assert.Equal(["GOOD", "WEAK", "NONE"], Sort(list, "Rssi", asc: false));
        Assert.Equal(["NONE", "WEAK", "GOOD"], Sort(list, "Snr", asc: true));
    }

    [Fact]
    public void Battery_and_altitude_sort_by_their_value()
    {
        var list = new[]
        {
            new HeardStation { Callsign = "HIGH", Battery = 90, Altitude = 800 },
            new HeardStation { Callsign = "LOW",  Battery = 15, Altitude = 120 },
        };

        Assert.Equal(["LOW", "HIGH"], Sort(list, "Battery", asc: true));
        Assert.Equal(["HIGH", "LOW"], Sort(list, "Altitude", asc: false));
    }

    [Fact]
    public void Distance_uses_the_given_function_and_sorts_unknown_distances_first_ascending()
    {
        var list = new[] { St("FAR"), St("NEAR"), St("UNKNOWN") };
        double? Dist(HeardStation s) => s.Callsign switch { "NEAR" => 3.5, "FAR" => 120.0, _ => null };

        Assert.Equal(["UNKNOWN", "NEAR", "FAR"], Sort(list, "Distance", asc: true, distance: Dist));
        Assert.Equal(["FAR", "NEAR", "UNKNOWN"], Sort(list, "Distance", asc: false, distance: Dist));
    }

    [Fact]
    public void Name_column_uses_the_given_sort_text()
    {
        var list = new[] { St("A1"), St("B2"), St("C3") };
        string Name(HeardStation s) => s.Callsign switch { "A1" => "Zoe", "B2" => "Anna", _ => "Max" };

        Assert.Equal(["B2", "C3", "A1"], Sort(list, "QrzName", asc: true, name: Name));
    }

    [Fact]
    public void Sorting_does_not_change_the_source_list()
    {
        var list = new List<HeardStation> { St("B"), St("A") };
        _ = Sort(list, "Callsign", asc: true);

        Assert.Equal(["B", "A"], list.Select(s => s.Callsign));
    }
}
