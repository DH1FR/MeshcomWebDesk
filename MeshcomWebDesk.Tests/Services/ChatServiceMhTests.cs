using MeshcomWebDesk.Models;

namespace MeshcomWebDesk.Tests.Services;

/// <summary>How <see cref="MeshcomWebDesk.Services.ChatService"/> builds and maintains the heard-stations (MH) list.</summary>
public sealed class ChatServiceMhTests : IDisposable
{
    private readonly ChatServiceHarness _h = new();
    private MeshcomWebDesk.Services.ChatService Chat => _h.Chat;

    public void Dispose() => _h.Dispose();

    private HeardStation Station(string call) =>
        Chat.MhList.Single(s => s.Callsign == call);

    // ── creating and updating stations ───────────────────────────────────────────────────────────

    [Fact]
    public void First_message_creates_the_station_with_its_values()
    {
        Chat.AddIncomingMessage(_h.Msg("DL1ABC-1", text: "Servus", rssi: -95, snr: 6.5));

        var s = Station("DL1ABC-1");
        Assert.Equal(1, s.MessageCount);
        Assert.Equal("Servus", s.LastMessage);
        Assert.Equal("*", s.LastDestination);
        Assert.Equal(-95, s.LastRssi);
        Assert.Equal(6.5, s.LastSnr);
        Assert.Equal(0, s.HopCount);
        Assert.Equal("lora", s.LastSrcType);
        Assert.True(s.DirectLinkConfirmed);
        Assert.Equal(ChatServiceHarness.T0, s.FirstHeard);
    }

    [Fact]
    public void Further_messages_update_the_same_station()
    {
        Chat.AddIncomingMessage(_h.Msg("DL1ABC-1", text: "one", rssi: -95, at: ChatServiceHarness.T0));
        Chat.AddIncomingMessage(_h.Msg("DL1ABC-1", text: "two", rssi: -80, at: ChatServiceHarness.T0.AddMinutes(5)));

        var s = Station("DL1ABC-1");
        Assert.Equal(2, s.MessageCount);
        Assert.Equal("two", s.LastMessage);
        Assert.Equal(-80, s.LastRssi);
        Assert.Equal(ChatServiceHarness.T0, s.FirstHeard);
        Assert.Equal(ChatServiceHarness.T0.AddMinutes(5), s.LastHeard);
    }

    [Fact]
    public void Station_names_are_case_insensitive()
    {
        Chat.AddIncomingMessage(_h.Msg("DL1ABC-1"));
        Chat.AddIncomingMessage(_h.Msg("dl1abc-1"));

        Assert.Single(Chat.MhList);
        Assert.Equal(2, Chat.MhList[0].MessageCount);
    }

    [Fact]
    public void Mh_list_is_sorted_by_last_heard_newest_first()
    {
        Chat.AddIncomingMessage(_h.Msg("OLD",    at: ChatServiceHarness.T0));
        Chat.AddIncomingMessage(_h.Msg("NEWEST", at: ChatServiceHarness.T0.AddMinutes(30)));
        Chat.AddIncomingMessage(_h.Msg("MIDDLE", at: ChatServiceHarness.T0.AddMinutes(10)));

        Assert.Equal(["NEWEST", "MIDDLE", "OLD"], Chat.MhList.Select(s => s.Callsign));
    }

    [Fact]
    public void Message_without_sender_does_not_create_a_station()
    {
        Chat.AddIncomingMessage(_h.Msg(""));

        Assert.Empty(Chat.MhList);
    }

    [Fact]
    public void Position_beacon_creates_a_station_without_counting_a_message()
    {
        Chat.AddPositionBeacon(ChatServiceHarness.Position("DL2POS-1", 50.5, 9.5));

        var s = Station("DL2POS-1");
        Assert.Equal(0, s.MessageCount);
        Assert.Equal(50.5, s.Latitude);
        Assert.Equal(9.5, s.Longitude);
        Assert.Equal(300, s.Altitude);
        Assert.NotNull(s.LastPositionTime);
        Assert.False(s.DirectLinkConfirmed);   // a beacon alone says nothing about a direct link
    }

    [Fact]
    public void Position_survives_later_messages_and_is_replaced_by_a_new_position()
    {
        Chat.AddPositionBeacon(ChatServiceHarness.Position("DL2POS-1", 50.5, 9.5));
        Chat.AddIncomingMessage(_h.Msg("DL2POS-1"));
        Assert.Equal(50.5, Station("DL2POS-1").Latitude);
        Assert.Equal(1, Station("DL2POS-1").MessageCount);

        Chat.AddPositionBeacon(ChatServiceHarness.Position("DL2POS-1", 48.1, 11.6, ChatServiceHarness.T0.AddHours(1)));
        Assert.Equal(48.1, Station("DL2POS-1").Latitude);
    }

    [Fact]
    public void Telemetry_fills_the_sensor_values_and_opens_no_tab()
    {
        Chat.AddTelemetry(ChatServiceHarness.Telemetry("DL3WX-1", 21.5));

        var s = Station("DL3WX-1");
        Assert.Equal(21.5, s.Temp1);
        Assert.Equal(55, s.Humidity);
        Assert.Equal(1013, s.Pressure);
        Assert.NotNull(s.LastTelemetryTime);
        Assert.Equal(0, s.MessageCount);
        Assert.Empty(Chat.Tabs);
    }

    [Fact]
    public void A_newer_telemetry_replaces_the_values()
    {
        Chat.AddTelemetry(ChatServiceHarness.Telemetry("DL3WX-1", 21.5));
        Chat.AddTelemetry(ChatServiceHarness.Telemetry("DL3WX-1", 18.0, ChatServiceHarness.T0.AddMinutes(10)));

        Assert.Equal(18.0, Station("DL3WX-1").Temp1);
    }

    [Fact]
    public void Hardware_and_firmware_are_remembered()
    {
        var m = _h.Msg("DL1ABC-1");
        m.HwId = 43; m.Firmware = "4.41a"; m.Battery = 77; m.MaxHop = 5;
        Chat.AddIncomingMessage(m);

        var s = Station("DL1ABC-1");
        Assert.Equal(43, s.HwId);
        Assert.Equal("4.41a", s.Firmware);
        Assert.Equal(77, s.Battery);
        Assert.Equal(5, s.MaxHop);
    }

    // ── hops and relay paths ─────────────────────────────────────────────────────────────────────

    [Fact]
    public void Relay_path_gives_the_hop_count()
    {
        Chat.AddIncomingMessage(_h.Msg("DL4REL-1", relayPath: "DL4REL-1,DB0MID-2,DB0HOP-3"));

        var s = Station("DL4REL-1");
        Assert.Equal(2, s.HopCount);
        Assert.Equal("DL4REL-1,DB0MID-2,DB0HOP-3", s.LastRelayPath);
        Assert.Equal(1, s.RelayPathCount);
        Assert.False(s.DirectLinkConfirmed);
    }

    [Fact]
    public void Same_relay_path_is_counted_and_a_different_one_starts_over()
    {
        const string p1 = "DL4REL-1,DB0MID-2";
        const string p2 = "DL4REL-1,DB0OTH-9,DB0MID-2";
        Chat.AddIncomingMessage(_h.Msg("DL4REL-1", relayPath: p1));
        Chat.AddIncomingMessage(_h.Msg("DL4REL-1", relayPath: p1));
        Assert.Equal(2, Station("DL4REL-1").RelayPathCount);

        Chat.AddIncomingMessage(_h.Msg("DL4REL-1", relayPath: p2));

        var s = Station("DL4REL-1");
        Assert.Equal(1, s.RelayPathCount);
        Assert.Equal(2, s.HopCount);
        Assert.Equal(2, s.RelayPathHistory.Count);
        Assert.Equal(2, s.RelayPathHistory.Single(p => p.Path == p1).Count);
    }

    [Fact]
    public void Direct_reception_after_a_relayed_one_resets_the_hops()
    {
        Chat.AddIncomingMessage(_h.Msg("DL4REL-1", relayPath: "DL4REL-1,DB0MID-2"));
        Assert.Equal(1, Station("DL4REL-1").HopCount);

        Chat.AddIncomingMessage(_h.Msg("DL4REL-1", at: ChatServiceHarness.T0.AddMinutes(1)));   // no relay path, src lora

        var s = Station("DL4REL-1");
        Assert.Equal(0, s.HopCount);
        Assert.Null(s.LastRelayPath);
        Assert.Equal(0, s.RelayPathCount);
        Assert.True(s.DirectLinkConfirmed);
    }

    [Fact]
    public void A_message_over_a_gateway_does_not_reset_the_hops()
    {
        Chat.AddIncomingMessage(_h.Msg("DL4REL-1", relayPath: "DL4REL-1,DB0MID-2"));

        Chat.AddIncomingMessage(_h.Msg("DL4REL-1", srcType: "udp", at: ChatServiceHarness.T0.AddMinutes(1)));

        var s = Station("DL4REL-1");
        Assert.Equal(1, s.HopCount);
        Assert.Equal("DL4REL-1,DB0MID-2", s.LastRelayPath);
        Assert.Equal("udp", s.LastSrcType);
    }

    [Fact]
    public void Old_relay_paths_are_dropped_when_the_station_is_heard_directly_much_later()
    {
        Chat.AddIncomingMessage(_h.Msg("DL4REL-1", relayPath: "DL4REL-1,DB0MID-2"));

        Chat.AddIncomingMessage(_h.Msg("DL4REL-1", at: ChatServiceHarness.T0.AddHours(3)));

        Assert.Empty(Station("DL4REL-1").RelayPathHistory);
    }

    [Fact]
    public void A_recent_relay_path_is_kept_when_the_station_is_heard_directly_shortly_after()
    {
        Chat.AddIncomingMessage(_h.Msg("DL4REL-1", relayPath: "DL4REL-1,DB0MID-2"));

        Chat.AddIncomingMessage(_h.Msg("DL4REL-1", at: ChatServiceHarness.T0.AddMinutes(10)));

        Assert.Single(Station("DL4REL-1").RelayPathHistory);
    }

    // ── duplicates ───────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void The_same_message_id_is_stored_only_once()
    {
        Chat.AddIncomingMessage(_h.Msg("DL1ABC-1", text: "hi", msgId: "AABBCCDD"));
        Chat.AddIncomingMessage(_h.Msg("DL1ABC-1", text: "hi", msgId: "AABBCCDD"));

        Assert.Equal(1, Station("DL1ABC-1").MessageCount);
        Assert.Single(Chat.AllMessages);
    }

    [Fact]
    public void Same_text_with_different_message_ids_are_two_messages()
    {
        Chat.AddIncomingMessage(_h.Msg("DL1ABC-1", text: "73", msgId: "00000001"));
        Chat.AddIncomingMessage(_h.Msg("DL1ABC-1", text: "73", msgId: "00000002"));

        Assert.Equal(2, Station("DL1ABC-1").MessageCount);
    }

    [Fact]
    public void Without_message_id_the_same_text_is_a_duplicate()
    {
        Chat.AddIncomingMessage(_h.Msg("DL1ABC-1", text: "hi", msgId: null));
        Chat.AddIncomingMessage(_h.Msg("DL1ABC-1", text: "hi", msgId: null));

        Assert.Equal(1, Station("DL1ABC-1").MessageCount);
    }

    // ── blacklist ────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Blacklisted_sender_is_heard_but_gets_no_tab()
    {
        using var h = new ChatServiceHarness(s => s.BlacklistCallsigns = ["DL6BAD-*"]);

        h.Chat.AddIncomingMessage(h.Msg("DL6BAD-7", to: ChatServiceHarness.MyCallsign));

        Assert.Single(h.Chat.MhList);
        Assert.Single(h.Chat.AllMessages);
        Assert.Empty(h.Chat.Tabs);
    }

    // ── signal patch (KISS RxMeta) ───────────────────────────────────────────────────────────────

    [Fact]
    public void Signal_metadata_is_patched_onto_a_known_station()
    {
        Chat.AddIncomingMessage(_h.Msg("DL1ABC-1", rssi: null, snr: null));

        Chat.ApplySignalMetadata(null, "DL1ABC-1", -101, 3.25);

        var s = Station("DL1ABC-1");
        Assert.Equal(-101, s.LastRssi);
        Assert.Equal(3.25, s.LastSnr);
    }

    [Fact]
    public void Signal_metadata_for_an_unknown_station_is_ignored()
    {
        Chat.ApplySignalMetadata(null, "NOBODY", -101, 3.25);

        Assert.Empty(Chat.MhList);
    }

    // ── maintenance ──────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Purge_removes_only_stations_older_than_the_configured_age()
    {
        using var h = new ChatServiceHarness(s => s.MhMaxAgeHours = 24);
        h.Chat.AddIncomingMessage(h.Msg("OLD", at: DateTime.Now.AddHours(-30)));
        h.Chat.AddIncomingMessage(h.Msg("FRESH", at: DateTime.Now.AddHours(-2)));

        var removed = h.Chat.PurgeMhListByAge();

        Assert.Equal(1, removed);
        Assert.Equal(["FRESH"], h.Chat.MhList.Select(s => s.Callsign));
    }

    [Fact]
    public void Purge_does_nothing_when_the_age_limit_is_off()
    {
        _h.Chat.AddIncomingMessage(_h.Msg("OLD", at: DateTime.Now.AddDays(-400)));

        Assert.Equal(0, _h.Chat.PurgeMhListByAge());
        Assert.Single(_h.Chat.MhList);
    }

    [Fact]
    public void Single_station_can_be_removed_and_the_list_cleared()
    {
        Chat.AddIncomingMessage(_h.Msg("A"));
        Chat.AddIncomingMessage(_h.Msg("B"));

        Chat.RemoveFromMhList("a");
        Assert.Equal(["B"], Chat.MhList.Select(s => s.Callsign));

        Chat.ClearMhList();
        Assert.Empty(Chat.MhList);
    }

    // ── change notifications ─────────────────────────────────────────────────────────────────────

    [Fact]
    public void A_new_station_raises_the_mh_change_event()
    {
        var raised = 0;
        Chat.OnMhChange += () => raised++;

        Chat.AddIncomingMessage(_h.Msg("DL1ABC-1"));

        Assert.True(raised >= 1);
    }

    [Fact]
    public void Every_heard_packet_is_reported_to_the_map()
    {
        var heard = new List<string>();
        Chat.OnPacketHeard += m => heard.Add(m.From);

        Chat.AddIncomingMessage(_h.Msg("DL1ABC-1"));
        Chat.AddPositionBeacon(ChatServiceHarness.Position("DL2POS-1", 50, 9));
        Chat.AddTelemetry(ChatServiceHarness.Telemetry("DL3WX-1", 20));

        Assert.Equal(["DL1ABC-1", "DL2POS-1", "DL3WX-1"], heard);
    }
}
