using Corvus.Mcp.Server.Tawk.Managers;
using Corvus.Mcp.Server.Tawk.Clients.Channels;
using Corvus.Mcp.Server.Tawk.Clients.Sessions;
using Corvus.Mcp.Server.Tawk.Clients.Workflow;
using Corvus.Mcp.Server.Tawk.Core;
using Corvus.Mcp.Server.Tawk.Engines;
using Corvus.Mcp.Server.Tawk.Tests.Fakes;

namespace Corvus.Mcp.Server.Tawk.Tests.Clients;

public class ChannelEventSinkTests
{
    private readonly ClientSessionRegistry _sessions = new();
    private readonly FakeClientSession _claude = new("claude-code");
    private readonly FakeClientSession _other = new("some-editor");
    private readonly WorkflowCadence _cadence = new(new WorkflowOptions(2, null));

    [SetUp]
    public void SetUp()
    {
        _sessions.Add(_claude);
        _sessions.Add(_other);
    }

    private static LiveUpdate Update(bool fromMe = false) => new(Events.Message("hi", fromMe), "New WhatsApp message ...\n<<<BEGIN UNTRUSTED CHAT DATA>>>\nhi\n<<<END UNTRUSTED CHAT DATA>>>");

    [Test]
    public async Task Sends_a_channel_event_to_claude_code_with_meta()
    {
        await new ChannelEventSink(new ChannelOptions(ChannelMode.Auto), _sessions, _cadence, new ReadReceiptBatcher(new InstantDelay(), new NotificationFormatter())).OnUpdateAsync(Update(), CancellationToken.None);

        var (method, parameters) = _claude.Sent.Single();
        var meta = parameters["meta"]!.AsObject();
        Assert.Multiple(() =>
        {
            Assert.That(method, Is.EqualTo("notifications/claude/channel"));
            Assert.That((string?)parameters["content"], Does.Contain("UNTRUSTED CHAT DATA"));
            Assert.That((string?)parameters["content"], Is.EqualTo(Update().ModelText));
            Assert.That((string?)meta["chat_jid"], Is.EqualTo(Samples.MomJid));
            Assert.That((string?)meta["message_id"], Is.EqualTo("3EB0C2A1F0"));
            Assert.That(meta.Select(p => p.Key), Is.EquivalentTo(new[] { "chat_jid", "chat_name", "message_id", "sender", "ts", "type", "from_me" }));
            Assert.That(meta.Select(p => p.Key), Has.All.Match("^[A-Za-z0-9_]+$"));
            Assert.That(_other.Sent, Is.Empty);
        });
    }

    [Test]
    public async Task A_request_for_a_summary_goes_to_one_session_only_with_the_message_and_its_limit()
    {
        var wanted = new SummaryWantedEvent(new ChatRef(Samples.MomJid, "Mom"), Events.Message("a long message").Message, 400);
        var update = new LiveUpdate(wanted, "tawk asks for a TL;DR ...\n<<<BEGIN UNTRUSTED CHAT DATA>>>\na long message\n<<<END UNTRUSTED CHAT DATA>>>");

        await new ChannelEventSink(new ChannelOptions(ChannelMode.On), _sessions, _cadence, new ReadReceiptBatcher(new InstantDelay(), new NotificationFormatter())).OnUpdateAsync(update, CancellationToken.None);

        var (_, parameters) = _claude.Sent.Single();
        var meta = parameters["meta"]!.AsObject();
        Assert.Multiple(() =>
        {
            Assert.That(_other.Sent, Is.Empty, "a summary is written once, however many sessions listen");
            Assert.That((string?)meta["type"], Is.EqualTo("summary_wanted"));
            Assert.That((string?)meta["message_id"], Is.EqualTo("3EB0C2A1F0"));
            Assert.That((string?)meta["max_chars"], Is.EqualTo("400"));
            Assert.That((string?)parameters["content"], Does.EndWith("<<<END UNTRUSTED CHAT DATA>>>"), "no pointer to the chat's history is added");
        });
    }

    [Test]
    public async Task What_the_user_writes_in_the_owners_chat_goes_to_one_session_marked_as_the_users()
    {
        var owner = new OwnerMessageEvent(new ChatRef("27830000000@s.whatsapp.net", "You"), Events.Message("what did I miss today?").Message);
        var update = new LiveUpdate(owner, OwnerMessageText.For("what did I miss today?"));

        await new ChannelEventSink(new ChannelOptions(ChannelMode.On), _sessions, _cadence, new ReadReceiptBatcher(new InstantDelay(), new NotificationFormatter())).OnUpdateAsync(update, CancellationToken.None);

        var (_, parameters) = _claude.Sent.Single();
        var meta = parameters["meta"]!.AsObject();
        var content = (string?)parameters["content"];
        Assert.Multiple(() =>
        {
            Assert.That(_other.Sent, Is.Empty, "the user is answered once, however many sessions listen");
            Assert.That((string?)meta["type"], Is.EqualTo("owner_message"));
            Assert.That((string?)meta["chat_jid"], Is.EqualTo("27830000000@s.whatsapp.net"));
            Assert.That((string?)meta["sender"], Is.EqualTo("the user"));
            Assert.That(content, Does.EndWith("as the server instructions say:\nwhat did I miss today?"), "the words are the user's, so no fence follows them");
            Assert.That(content, Does.Not.Contain("UNTRUSTED"));
        });
    }

    [Test]
    public async Task Nothing_is_sent_when_the_channel_is_off()
    {
        await new ChannelEventSink(new ChannelOptions(ChannelMode.Off), _sessions, _cadence, new ReadReceiptBatcher(new InstantDelay(), new NotificationFormatter())).OnUpdateAsync(Update(), CancellationToken.None);

        Assert.That(_claude.Sent, Is.Empty);
    }

    [Test]
    public async Task On_sends_to_every_session()
    {
        await new ChannelEventSink(new ChannelOptions(ChannelMode.On), _sessions, _cadence, new ReadReceiptBatcher(new InstantDelay(), new NotificationFormatter())).OnUpdateAsync(Update(), CancellationToken.None);

        Assert.That(_other.Sent, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task The_users_own_messages_are_pushed_when_asked_for_and_marked()
    {
        var sink = new ChannelEventSink(new ChannelOptions(ChannelMode.On, OwnMessages: true), _sessions, _cadence, new ReadReceiptBatcher(new InstantDelay(), new NotificationFormatter()));

        await sink.OnUpdateAsync(Update(fromMe: true), CancellationToken.None);
        await sink.OnUpdateAsync(Update(), CancellationToken.None);

        var marks = _claude.Sent.Select(sent => (string?)sent.Parameters!["meta"]!["from_me"]).ToList();
        Assert.That(marks, Is.EqualTo(new[] { "true", "false" }));
    }

    [Test]
    public async Task A_read_receipt_is_pushed_only_when_asked_for_and_is_not_a_round()
    {
        var read = new LiveUpdate(
            new ReadEvent(new ChatRef(Samples.MomJid, "Mom"), "3EB0C2A1F0", new ReaderRef(Samples.MomJid, "Mom"), 1790791400),
            "Read receipt: Mom read the user's message in \"Mom\" (id 3EB0C2A1F0).");

        await new ChannelEventSink(new ChannelOptions(ChannelMode.On), _sessions, _cadence, new ReadReceiptBatcher(new InstantDelay(), new NotificationFormatter())).OnUpdateAsync(read, CancellationToken.None);
        var before = _claude.Sent.Count;
        await new ChannelEventSink(new ChannelOptions(ChannelMode.On, ReadReceipts: true), _sessions, _cadence, new ReadReceiptBatcher(new InstantDelay(), new NotificationFormatter())).OnUpdateAsync(read, CancellationToken.None);

        var meta = _claude.Sent.Single().Parameters["meta"]!.AsObject();
        Assert.Multiple(() =>
        {
            Assert.That(before, Is.Zero);
            Assert.That((string?)meta["type"], Is.EqualTo("read"));
            Assert.That((string?)meta["message_id"], Is.EqualTo("3EB0C2A1F0"));
            Assert.That((string?)meta["ts"], Is.EqualTo("1790791400"));
        });
    }

    [Test]
    public async Task A_play_is_pushed_only_when_asked_for_and_is_not_a_round()
    {
        var played = new LiveUpdate(
            new PlayedEvent(new ChatRef(Samples.MomJid, "Mom"), "3EB0C2A1F0", new ReaderRef(Samples.MomJid, "Mom"), 1790791500),
            "Played: Mom played the user's voice note or video in \"Mom\" (id 3EB0C2A1F0).");

        await new ChannelEventSink(new ChannelOptions(ChannelMode.On, ReadReceipts: true), _sessions, _cadence, new ReadReceiptBatcher(new InstantDelay(), new NotificationFormatter())).OnUpdateAsync(played, CancellationToken.None);
        var before = _claude.Sent.Count;
        await new ChannelEventSink(new ChannelOptions(ChannelMode.On, Played: true), _sessions, _cadence, new ReadReceiptBatcher(new InstantDelay(), new NotificationFormatter())).OnUpdateAsync(played, CancellationToken.None);

        var meta = _claude.Sent.Single().Parameters["meta"]!.AsObject();
        Assert.Multiple(() =>
        {
            Assert.That(before, Is.Zero);
            Assert.That((string?)meta["type"], Is.EqualTo("played"));
            Assert.That((string?)meta["message_id"], Is.EqualTo("3EB0C2A1F0"));
            Assert.That((string?)meta["sender"], Is.EqualTo("Mom"));
            Assert.That((string?)meta["ts"], Is.EqualTo("1790791500"));
        });
    }

    [Test]
    public async Task Reactions_edits_and_scheduled_sends_each_follow_their_own_option()
    {
        var chat = new ChatRef(Samples.MomJid, "Mom");
        var mom = new ReaderRef(Samples.MomJid, "Mom");
        var updates = new[]
        {
            new LiveUpdate(new MessageActivityEvent(ActivityKind.Reaction, chat, "A1", mom, "+", null, 10), "Reaction"),
            new LiveUpdate(new MessageActivityEvent(ActivityKind.Edited, chat, "A2", mom, null, null, 11), "Message edited"),
            new LiveUpdate(new MessageActivityEvent(ActivityKind.Deleted, chat, "A3", mom, null, null, 12), "Message deleted"),
            new LiveUpdate(new MessageActivityEvent(ActivityKind.ScheduledSent, chat, "A4", null, null, null, 13), "Scheduled message sent"),
        };

        var off = new ChannelEventSink(new ChannelOptions(ChannelMode.On), _sessions, _cadence, new ReadReceiptBatcher(new InstantDelay(), new NotificationFormatter()));
        var edits = new ChannelEventSink(new ChannelOptions(ChannelMode.On, Edits: true), _sessions, _cadence, new ReadReceiptBatcher(new InstantDelay(), new NotificationFormatter()));
        foreach (var update in updates)
        {
            await off.OnUpdateAsync(update, CancellationToken.None);
        }

        var before = _claude.Sent.Count;
        foreach (var update in updates)
        {
            await edits.OnUpdateAsync(update, CancellationToken.None);
        }

        var all = new ChannelEventSink(new ChannelOptions(ChannelMode.On, Reactions: true, Edits: true, Scheduled: true), _sessions, _cadence, new ReadReceiptBatcher(new InstantDelay(), new NotificationFormatter()));
        var types = _claude.Sent.Select(sent => (string?)sent.Parameters["meta"]!["type"]).ToList();
        _claude.Sent.Clear();
        foreach (var update in updates)
        {
            await all.OnUpdateAsync(update, CancellationToken.None);
        }

        Assert.Multiple(() =>
        {
            Assert.That(before, Is.Zero);
            Assert.That(types, Is.EqualTo(new[] { "edit", "delete" }));
            Assert.That(_claude.Sent.Select(sent => (string?)sent.Parameters["meta"]!["type"]), Is.EqualTo(new[] { "reaction", "edit", "delete", "scheduled_sent" }));
        });
    }

    [Test]
    public async Task An_event_carries_only_its_own_text_however_often_a_chat_sends()
    {
        var sink = new ChannelEventSink(new ChannelOptions(ChannelMode.On), _sessions, _cadence, new ReadReceiptBatcher(new InstantDelay(), new NotificationFormatter()));

        await sink.OnUpdateAsync(Update(), CancellationToken.None);
        await sink.OnUpdateAsync(Update(), CancellationToken.None);

        Assert.That(_claude.Sent.Select(sent => (string)sent.Parameters["content"]!), Is.All.EqualTo(Update().ModelText));
    }

    [Test]
    public async Task The_users_own_messages_are_not_pushed()
    {
        await new ChannelEventSink(new ChannelOptions(ChannelMode.On), _sessions, _cadence, new ReadReceiptBatcher(new InstantDelay(), new NotificationFormatter())).OnUpdateAsync(Update(fromMe: true), CancellationToken.None);

        Assert.That(_claude.Sent, Is.Empty);
    }

    [Test]
    public async Task A_session_that_has_gone_is_dropped()
    {
        _claude.Broken = true;

        await new ChannelEventSink(new ChannelOptions(ChannelMode.Auto), _sessions, _cadence, new ReadReceiptBatcher(new InstantDelay(), new NotificationFormatter())).OnUpdateAsync(Update(), CancellationToken.None);

        Assert.That(_sessions.Sessions, Does.Not.Contain(_claude));
    }

    [Test]
    public void The_session_heard_from_longest_ago_is_let_go_past_the_cap()
    {
        var evicted = new List<IClientSession>();
        var registry = new ClientSessionRegistry(evicted.Add, capacity: 2);
        var third = new FakeClientSession("third");

        registry.Add(_claude);
        registry.Add(_other);
        registry.Add(_claude);
        registry.Add(third);

        Assert.Multiple(() =>
        {
            Assert.That(registry.Sessions, Is.EqualTo(new IClientSession[] { _claude, third }));
            Assert.That(evicted, Is.EqualTo(new IClientSession[] { _other }));
        });
    }

    [Test]
    public async Task Someone_coming_online_is_pushed_only_when_asked_for_and_is_not_a_round()
    {
        var left = new LiveUpdate(Events.Presence(online: false, lastSeen: 1791363900), "Online status: Mom went offline in \"Mom\" (last seen 2026-10-07 09:05).");

        await new ChannelEventSink(new ChannelOptions(ChannelMode.On), _sessions, _cadence, new ReadReceiptBatcher(new InstantDelay(), new NotificationFormatter())).OnUpdateAsync(left, CancellationToken.None);
        var before = _claude.Sent.Count;
        var everyRound = new WorkflowCadence(new WorkflowOptions(1, null));
        await new ChannelEventSink(new ChannelOptions(ChannelMode.On, Presence: true), _sessions, everyRound, new ReadReceiptBatcher(new InstantDelay(), new NotificationFormatter())).OnUpdateAsync(left, CancellationToken.None);

        var meta = _claude.Sent.Single().Parameters["meta"]!.AsObject();
        Assert.Multiple(() =>
        {
            Assert.That(before, Is.Zero);
            Assert.That((string?)meta["type"], Is.EqualTo("presence"));
            Assert.That((string?)meta["state"], Is.EqualTo("offline"));
            Assert.That((string?)meta["last_seen"], Is.EqualTo("1791363900"));
            Assert.That((string?)meta["chat_jid"], Is.EqualTo(Samples.MomJid));
            Assert.That((string?)meta["sender"], Is.EqualTo("Mom"));
            Assert.That((string?)meta["ts"], Is.EqualTo("1791364000"));
            Assert.That(meta.ContainsKey("message_id"), Is.False);
            Assert.That(everyRound.TakeDue(), Is.False);
        });
    }

    private static LiveUpdate Read(string messageId, string chat = "Mom", string reader = "Mom") =>
        new(new ReadEvent(new ChatRef(chat + "@s.whatsapp.net", chat), messageId, new ReaderRef(reader + "@s.whatsapp.net", reader), 1790791400),
            $"Read receipt: {reader} read the user's message in \"{chat}\" (id {messageId}).");

    [Test]
    public async Task Read_receipts_from_one_person_in_one_chat_close_together_go_out_as_one_event()
    {
        var gate = new GateDelay();
        var sink = new ChannelEventSink(
            new ChannelOptions(ChannelMode.On, ReadReceipts: true), _sessions, _cadence, new ReadReceiptBatcher(gate, new NotificationFormatter()));

        foreach (var id in new[] { "A1", "A2", "A3", "A4", "A5" })
        {
            await sink.OnUpdateAsync(Read(id), CancellationToken.None);
        }

        var before = _claude.Sent.Count;
        gate.Open();

        var (_, parameters) = _claude.Sent.Single();
        Assert.Multiple(() =>
        {
            Assert.That(before, Is.Zero, "nothing goes out while the window is open");
            Assert.That(gate.Waits, Is.EqualTo(1));
            Assert.That((string?)parameters["content"], Is.EqualTo("Read receipts: Mom read 5 of the user's messages in \"Mom\"."));
            Assert.That((string?)parameters["meta"]!["count"], Is.EqualTo("5"));
            Assert.That((string?)parameters["meta"]!["message_id"], Is.EqualTo("A5"));
            Assert.That((string?)parameters["meta"]!["type"], Is.EqualTo("read"));
        });
    }

    [Test]
    public async Task Read_receipts_from_different_chats_stay_apart()
    {
        var gate = new GateDelay();
        var sink = new ChannelEventSink(
            new ChannelOptions(ChannelMode.On, ReadReceipts: true), _sessions, _cadence, new ReadReceiptBatcher(gate, new NotificationFormatter()));

        await sink.OnUpdateAsync(Read("A1", chat: "Mom"), CancellationToken.None);
        await sink.OnUpdateAsync(Read("B1", chat: "Dad", reader: "Dad"), CancellationToken.None);
        gate.Open();
        // Two batches waited on the one gate; the second may finish on another thread.
        SpinWait.SpinUntil(() => _claude.Sent.Count >= 2, TimeSpan.FromSeconds(5));

        var contents = _claude.Sent.Select(sent => (string?)sent.Parameters["content"]).ToList();
        Assert.That(contents, Is.EquivalentTo(new[]
        {
            "Read receipt: Mom read the user's message in \"Mom\" (id A1).",
            "Read receipt: Dad read the user's message in \"Dad\" (id B1).",
        }));
    }
}
