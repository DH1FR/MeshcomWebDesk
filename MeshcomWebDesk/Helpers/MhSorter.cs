using MeshcomWebDesk.Models;

namespace MeshcomWebDesk.Helpers;

/// <summary>
/// Sorting of the heard-stations (MH) list by the column the user clicked. Kept out of the page so it can be tested.
/// </summary>
public static class MhSorter
{
    /// <summary>
    /// Sorts <paramref name="source"/> by <paramref name="column"/> ("Callsign", "QrzName", "MessageCount", "Altitude",
    /// "Distance", "Battery", "Rssi", "Snr", "HopCount"; anything else sorts by last heard).
    /// Missing values (no distance, no battery …) sort first ascending and last descending.
    /// </summary>
    /// <param name="distance">Distance of a station to the own position in km, or null when unknown.</param>
    /// <param name="qrzName">Text the name column is sorted by.</param>
    public static IEnumerable<HeardStation> Apply(
        IEnumerable<HeardStation> source, string column, bool ascending,
        Func<HeardStation, double?> distance, Func<HeardStation, string> qrzName)
    {
        var asc = ascending;
        return column switch
        {
            "Callsign"     => asc ? source.OrderBy(s => s.Callsign)      : source.OrderByDescending(s => s.Callsign),
            "QrzName"      => asc ? source.OrderBy(qrzName)              : source.OrderByDescending(qrzName),
            "MessageCount" => asc ? source.OrderBy(s => s.MessageCount)  : source.OrderByDescending(s => s.MessageCount),
            "Altitude"     => asc ? source.OrderBy(s => s.Altitude)      : source.OrderByDescending(s => s.Altitude),
            "Distance"     => asc ? source.OrderBy(distance)             : source.OrderByDescending(distance),
            "Battery"      => asc ? source.OrderBy(s => s.Battery)       : source.OrderByDescending(s => s.Battery),
            "Rssi"         => asc ? source.OrderBy(s => s.LastRssi)      : source.OrderByDescending(s => s.LastRssi),
            "Snr"          => asc ? source.OrderBy(s => s.LastSnr)       : source.OrderByDescending(s => s.LastSnr),
            "HopCount"     => asc ? source.OrderBy(HopSortKey).ThenByDescending(s => s.LastHeard)
                                  : source.OrderByDescending(HopSortKey).ThenByDescending(s => s.LastHeard),
            _              => asc ? source.OrderBy(s => s.LastHeard)     : source.OrderByDescending(s => s.LastHeard),
        };
    }

    /// <summary>
    /// Sort key for the hop column, matching the icons shown there: local/0-hop entries first,
    /// then stations heard directly over LoRa (📡), then gateway/UDP (🌐), then relayed ones by hop count.
    /// </summary>
    public static int HopSortKey(HeardStation s)
    {
        if (s.HopCount != 0) return 2 + s.HopCount;
        return s.LastSrcType switch
        {
            "lora" => 1,
            "udp"  => 2,
            _      => 0,
        };
    }
}
