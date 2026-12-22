using MeshcomWebDesk.Models;
using MeshcomWebDesk.Services;

namespace MeshcomWebDesk.Tests.Services;

/// <summary>Which tab an incoming message lands in, delivery confirmation of outgoing messages, ping timing and the snapshot.</summary>
public sealed class ChatServiceTabsTests : IDisposable
{
    private const string Me = ChatServiceHarness.MyCallsign;
    private readonly ChatServiceHarness _h = new();
    private ChatService Chat => _h.Chat;

    public void Dispose() => _h.Dispose();

    private MeshcomMessage Outgoing(string to, string text = "hello", DateTime? at = null) => new()
    {
        From = Me, To = to, Text = text, IsOutgoing = true, Timestamp = at ?? ChatServiceHarness.T0,
    };

    // ── tab routing ──────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Broadcast_from_an_unknown_station_goes_to_the_all_tab()
    {
        Chat.AddIncomingMessage(_h.Msg("DL1ABC-1", to: "*"));

        var tab = Assert.Single(Chat.Tabs);
        Assert.Equal("*", tab.Key);
        Assert.Equal(1, tab.UnreadCount);
    }

    [Fact]
    public void Message_to_us_opens_a_direct_tab_named_after_the_sender()
    {
        Chat.AddIncomingMessage(_h.Msg("DL1ABC-1", to: Me, text: "Hallo"));

        var tab = Assert.Single(Chat.Tabs);
        Assert.Equal("DL1ABC-1", tab.Key);
        Assert.Equal(1, tab.UnreadCount);
        Assert.Equal("Hallo", Assert.Single(Chat.GetTabMessages("DL1ABC-1")).Text);
    }

    [Fact]
    public void Message_to_our_callsign_is_matched_case_insensitively()
    {
        Chat.AddIncomingMessage(_h.Msg("DL1ABC-1", to: Me.ToLowerInvariant()));

        Assert.Equal("DL1ABC-1", Assert.Single(Chat.Tabs).Key);
    }

    [Fact]
    public void Numeric_destination_is_a_group_tab()
    {
        Chat.AddIncomingMessage(_h.Msg("DL1ABC-1", to: "262"));

        Assert.Equal("#262", Assert.Single(Chat.Tabs).Key);
    }

    [Fact]
    public void Group_filter_keeps_unlisted_groups_out_of_the_tabs_but_in_the_monitor()
    {
        using var h = new ChatServiceHarness(s => { s.GroupFilterEnabled = true; s.Groups = ["#262"]; });

        h.Chat.AddIncomingMessage(h.Msg("DL1ABC-1", to: "999"));
        h.Chat.AddIncomingMessage(h.Msg("DL1ABC-1", to: "262"));

        Assert.Equal(["#262"], h.Chat.Tabs.Select(t => t.Key));
        Assert.Equal(2, h.Chat.AllMessages.Count);
    }

    [Fact]
    public void Message_to_a_third_station_opens_no_tab_but_is_in_the_monitor()
    {
        Chat.AddIncomingMessage(_h.Msg("DL1ABC-1", to: "DL6WAB-1"));

        Assert.Empty(Chat.Tabs);
        Assert.Single(Chat.AllMessages);
    }

    [Fact]
    public void Broadcast_from_a_correspondent_addressed_to_us_goes_to_their_direct_tab()
    {
        Chat.OpenTab("DL1ABC-1");

        Chat.AddIncomingMessage(_h.Msg("DL1ABC-1", to: "*"));
        var viaBroadcast = Chat.GetTabMessages("*");

        Assert.Single(viaBroadcast);   // a plain broadcast still belongs to "all", only one addressed to us moves
        Assert.Empty(Chat.GetTabMessages("DL1ABC-1"));
    }

    [Fact]
    public void New_direct_tab_raises_its_event_once_and_later_messages_raise_the_direct_event()
    {
        var newTabs = new List<string>();
        var direct  = new List<string>();
        Chat.OnNewDirectTab += (call, _) => newTabs.Add(call);
        Chat.OnDirectMessage += (call, _) => direct.Add(call);

        Chat.AddIncomingMessage(_h.Msg("DL1ABC-1", to: Me));
        Chat.AddIncomingMessage(_h.Msg("DL1ABC-1", to: Me));

        Assert.Equal(["DL1ABC-1"], newTabs);
        Assert.Equal(["DL1ABC-1"], direct);
        Assert.Equal(2, Chat.GetTab("DL1ABC-1")!.UnreadCount);
    }

    [Fact]
    public void Clearing_unread_resets_the_counter_of_a_tab()
    {
        Chat.AddIncomingMessage(_h.Msg("DL1ABC-1", to: Me));
        Chat.AddIncomingMessage(_h.Msg("DL1ABC-1", to: Me));

        Chat.ClearUnread("DL1ABC-1");

        Assert.Equal(0, Chat.GetTab("DL1ABC-1")!.UnreadCount);
    }

    [Fact]
    public void Closing_a_tab_removes_it_but_keeps_the_station_in_the_mh_list()
    {
        Chat.AddIncomingMessage(_h.Msg("DL1ABC-1", to: Me));

        Chat.CloseTab("DL1ABC-1");

        Assert.Empty(Chat.Tabs);
        Assert.Single(Chat.MhList);
    }

    [Fact]
    public void Monitor_keeps_only_the_configured_number_of_messages()
    {
        using var h = new ChatServiceHarness(s => s.MonitorMaxMessages = 5);

        for (var i = 0; i < 12; i++) h.Chat.AddIncomingMessage(h.Msg("DL1ABC-1", text: $"m{i}"));

        Assert.Equal(5, h.Chat.AllMessages.Count);
        Assert.Contains(h.Chat.AllMessages, m => m.Text == "m11");
        Assert.DoesNotContain(h.Chat.AllMessages, m => m.Text == "m0");
    }

    // ── outgoing messages and their confirmation ─────────────────────────────────────────────────

    [Fact]
    public void Outgoing_message_opens_the_partners_tab()
    {
        Chat.AddOutgoingMessage(Outgoing("DL5PAL-1"));

        Assert.Equal("DL5PAL-1", Assert.Single(Chat.Tabs).Key);
        Assert.Single(Chat.GetTabMessages("DL5PAL-1"));
    }

    [Fact]
    public void Node_echo_gives_the_outgoing_message_its_sequence_number_and_message_id()
    {
        var msg = Outgoing("DL5PAL-1");
        Chat.AddOutgoingMessage(msg);

        Chat.AssignOutgoingSequence("DL5PAL-1", "123", null, "DB0VIA-1", "AABBCCDD");

        Assert.Equal("123", msg.SequenceNumber);
        Assert.Equal("AABBCCDD", msg.MsgId);
        Assert.Equal("DB0VIA-1", msg.ViaPath);
        Assert.True(msg.NodeEchoReceived);
        Assert.False(msg.IsAcknowledged);
    }

    [Fact]
    public void Ack_marks_the_message_delivered_over_lora_and_keeps_the_first_round_trip()
    {
        var msg = Outgoing("DL5PAL-1", at: ChatServiceHarness.T0);
        Chat.AddOutgoingMessage(msg);
        Chat.AssignOutgoingSequence("DL5PAL-1", "123");

        Chat.MarkMessageAcknowledged("123", null, "DL5PAL-1", isGateway: false, ackTimestamp: ChatServiceHarness.T0.AddSeconds(4));
        Chat.MarkMessageAcknowledged("123", null, "DL5PAL-1", isGateway: true,  ackTimestamp: ChatServiceHarness.T0.AddSeconds(9));

        Assert.True(msg.IsAcknowledged);
        Assert.True(msg.IsLoraDelivered);
        Assert.True(msg.IsGatewayDelivered);                          // flags add up
        Assert.Equal(TimeSpan.FromSeconds(4), msg.AckRoundTrip);      // the second ACK does not overwrite it
    }

    [Fact]
    public void Sequence_numbers_that_are_reused_acknowledge_the_newest_unacknowledged_message_for_that_partner()
    {
        var first  = Outgoing("DL5PAL-1", "one", ChatServiceHarness.T0);
        var second = Outgoing("DL5PAL-1", "two", ChatServiceHarness.T0.AddMinutes(1));
        Chat.AddOutgoingMessage(first);
        Chat.AssignOutgoingSequence("DL5PAL-1", "7");
        Chat.AddOutgoingMessage(second);
        Chat.AssignOutgoingSequence("DL5PAL-1", "7");

        Chat.MarkMessageAcknowledged("7", null, "DL5PAL-1", false, ChatServiceHarness.T0.AddMinutes(2));

        Assert.False(first.IsAcknowledged);
        Assert.True(second.IsAcknowledged);
    }

    [Fact]
    public void Ack_without_a_known_sequence_number_falls_back_to_the_oldest_pending_message_for_the_sender()
    {
        var older = Outgoing("DL5PAL-1", "one", DateTime.Now.AddMinutes(-2));
        var newer = Outgoing("DL5PAL-1", "two", DateTime.Now.AddMinutes(-1));
        Chat.AddOutgoingMessage(older);
        Chat.AddOutgoingMessage(newer);

        Chat.MarkMessageAcknowledged("999", null, "DL5PAL-1", false, DateTime.Now);

        Assert.True(older.IsAcknowledged);
        Assert.False(newer.IsAcknowledged);
        Assert.Equal("999", older.SequenceNumber);
    }

    [Fact]
    public void Ack_for_another_partner_does_not_touch_a_message()
    {
        var msg = Outgoing("DL5PAL-1", at: DateTime.Now.AddMinutes(-1));
        Chat.AddOutgoingMessage(msg);

        Chat.MarkMessageAcknowledged("55", null, "DL9OTH-1", false, DateTime.Now);

        Assert.False(msg.IsAcknowledged);
    }

    // ── ping ─────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Pong_reply_gets_the_round_trip_time_of_the_ping()
    {
        Chat.AddOutgoingMessage(Outgoing("DL5PAL-1", ">ping", ChatServiceHarness.T0));
        var pong = _h.Msg("DL5PAL-1", to: Me, text: "Pong!", at: ChatServiceHarness.T0.AddSeconds(7));

        Chat.AddIncomingMessage(pong);

        Assert.Equal(TimeSpan.FromSeconds(7), pong.PingRoundTrip);
    }

    [Fact]
    public void Pong_that_comes_too_late_or_without_a_ping_gets_no_round_trip()
    {
        var unsolicited = _h.Msg("DL7UNK-1", to: Me, text: "Pong!");
        Chat.AddIncomingMessage(unsolicited);
        Assert.Null(unsolicited.PingRoundTrip);

        Chat.AddOutgoingMessage(Outgoing("DL5PAL-1", ">ping", ChatServiceHarness.T0));
        var late = _h.Msg("DL5PAL-1", to: Me, text: "Pong!", at: ChatServiceHarness.T0.AddMinutes(10));
        Chat.AddIncomingMessage(late);
        Assert.Null(late.PingRoundTrip);
    }

    [Fact]
    public void A_second_pong_does_not_reuse_the_ping()
    {
        Chat.AddOutgoingMessage(Outgoing("DL5PAL-1", ">ping", ChatServiceHarness.T0));
        var first  = _h.Msg("DL5PAL-1", to: Me, text: "Pong!", at: ChatServiceHarness.T0.AddSeconds(3));
        var second = _h.Msg("DL5PAL-1", to: Me, text: "Pong!", at: ChatServiceHarness.T0.AddSeconds(5));

        Chat.AddIncomingMessage(first);
        Chat.AddIncomingMessage(second);

        Assert.NotNull(first.PingRoundTrip);
        Assert.Null(second.PingRoundTrip);
    }

    // ── snapshot (data kept across a restart) ────────────────────────────────────────────────────

    [Fact]
    public void Snapshot_restores_tabs_messages_and_the_mh_list()
    {
        Chat.AddIncomingMessage(_h.Msg("DL1ABC-1", to: Me, text: "Hallo"));
        Chat.AddIncomingMessage(_h.Msg("DL4REL-1", relayPath: "DL4REL-1,DB0MID-2"));
        Chat.AddPositionBeacon(ChatServiceHarness.Position("DL2POS-1", 50.5, 9.5));
        var snapshot = Chat.CreateSnapshot();

        using var other = new ChatServiceHarness();
        other.Chat.LoadSnapshot(snapshot);

        Assert.Equal(["*", "DL1ABC-1"], other.Chat.Tabs.Select(t => t.Key).Order());   // the broadcast of DL4REL-1 sits in "all"
        Assert.Equal("Hallo", Assert.Single(other.Chat.GetTabMessages("DL1ABC-1")).Text);
        Assert.Equal(3, other.Chat.MhList.Count);
        var rel = other.Chat.MhList.Single(s => s.Callsign == "DL4REL-1");
        Assert.Equal(1, rel.HopCount);
        Assert.Equal("DL4REL-1,DB0MID-2", rel.LastRelayPath);
        Assert.Equal(50.5, other.Chat.MhList.Single(s => s.Callsign == "DL2POS-1").Latitude);
    }

    [Fact]
    public void Clear_all_data_empties_tabs_monitor_and_mh_list()
    {
        Chat.AddIncomingMessage(_h.Msg("DL1ABC-1", to: Me));

        Chat.ClearAllData();

        Assert.Empty(Chat.Tabs);
        Assert.Empty(Chat.AllMessages);
        Assert.Empty(Chat.MhList);
    }
}
