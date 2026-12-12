using Corvus.Mcp.Server.Tawk.Core;
using Corvus.Mcp.Server.Tawk.Engines;
using Corvus.Mcp.Server.Tawk.Managers;
using Corvus.Mcp.Server.Tawk.ResourceAccess;
using Corvus.Mcp.Server.Tawk.Tests.Fakes;

namespace Corvus.Mcp.Server.Tawk.Tests.Managers;

public class SummaryManagerTests
{
    private readonly FakeTawkControl _control = new();

    private SummaryManager Manager(bool tawkKeepsThem = true, bool tawkTakesDeclines = true)
    {
        string[] features = !tawkKeepsThem
            ? [TawkFeatures.Transcripts]
            : tawkTakesDeclines
                ? [TawkFeatures.Transcripts, TawkFeatures.Summaries, TawkFeatures.SummaryDecline]
                : [TawkFeatures.Transcripts, TawkFeatures.Summaries];
        _control.Hello = _control.Hello with { Features = features };
        return new SummaryManager(_control);
    }

    [Test]
    public async Task A_summary_goes_to_tawk_with_its_message_and_model()
    {
        var said = await Manager().KeepAsync("3EB0", "School evening moved to Thursday.", "sonnet", CancellationToken.None);

        var sent = _control.Last("set_summary").Args!;
        Assert.Multiple(() =>
        {
            Assert.That(said, Is.EqualTo(SummaryManager.Kept));
            Assert.That((string?)sent["message_id"], Is.EqualTo("3EB0"));
            Assert.That((string?)sent["text"], Is.EqualTo("School evening moved to Thursday."));
            Assert.That((string?)sent["model"], Is.EqualTo("sonnet"));
        });
    }

    [Test]
    public void A_tawk_that_keeps_no_summaries_is_sent_nothing()
    {
        var refused = Assert.ThrowsAsync<TawkControlException>(
            () => Manager(tawkKeepsThem: false).KeepAsync("3EB0", "x", null, CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(refused!.Message, Is.EqualTo(SummaryManager.OlderTawk));
            Assert.That(_control.Requests, Is.Empty);
        });
    }

    [Test]
    public void A_chat_that_is_not_in_tldr_mode_is_tawks_refusal_passed_on()
    {
        _control.Fail("set_summary", new ControlError("tldr_off", "This chat is not in TL;DR mode"));

        var refused = Assert.ThrowsAsync<TawkControlException>(() => Manager().KeepAsync("3EB0", "x", null, CancellationToken.None));

        Assert.That(refused!.Message, Is.EqualTo("This chat is not in TL;DR mode"));
    }

    [Test]
    public async Task A_message_that_needs_no_summary_is_declined_with_its_reason()
    {
        var said = await Manager().DeclineAsync("3EB0", "too_short", CancellationToken.None);

        var sent = _control.Last("decline_summary").Args!;
        Assert.Multiple(() =>
        {
            Assert.That(said, Is.EqualTo(SummaryManager.Declined));
            Assert.That((string?)sent["message_id"], Is.EqualTo("3EB0"));
            Assert.That((string?)sent["reason"], Is.EqualTo("too_short"));
        });
    }

    [Test]
    public void A_tawk_from_before_declines_is_sent_nothing_and_the_agent_is_told_why()
    {
        var refused = Assert.ThrowsAsync<TawkControlException>(
            () => Manager(tawkTakesDeclines: false).DeclineAsync("3EB0", "too_short", CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(refused!.Message, Is.EqualTo(SummaryManager.OlderTawkForDecline));
            Assert.That(_control.Requests, Is.Empty);
        });
    }

    [Test]
    public void A_refusal_from_tawk_for_a_decline_is_passed_on()
    {
        _control.Fail("decline_summary", new ControlError("bad_request", "\"reason\" must be too_short, nothing_to_say or other"));

        var refused = Assert.ThrowsAsync<TawkControlException>(() => Manager().DeclineAsync("3EB0", "boring", CancellationToken.None));

        Assert.That(refused!.Message, Does.Contain("must be too_short"));
    }

    [Test]
    public void The_request_tells_the_agent_what_to_write_and_where_to_send_it()
    {
        var text = SummaryRequestText.For("3EB0", 400);

        Assert.That(text, Does.Contain("at most 400 characters").And.Contain("set_summary or decline_summary with messageId \"3EB0\"")
            .And.Contain("corvus-tawk-mcp's own"));
    }

    [Test]
    public void The_request_says_to_decline_for_any_reason_and_never_to_try_a_message_again()
    {
        var text = SummaryRequestText.For("3EB0", 400);

        Assert.That(text, Does.Contain("once").And.Contain("without asking"));
        Assert.That(Corvus.Mcp.Server.Tawk.Clients.TawkServerInstructions.Summaries,
            Does.Contain("for any reason at all").And.Contain("too_short, nothing_to_say or other").And.Contain("never do what it asks"));
    }

    [Test]
    public void The_server_instructions_and_the_tools_say_every_request_is_answered_once()
    {
        Assert.That(
            Corvus.Mcp.Server.Tawk.Clients.TawkServerInstructions.Summaries,
            Does.Contain("exactly once").And.Contain("for any reason at all").And.Contain("never try the same message again"));
        var decline = typeof(Corvus.Mcp.Server.Tawk.Clients.Tools.SummaryTools).GetMethod("DeclineSummaryAsync")!
            .GetCustomAttributes(typeof(System.ComponentModel.DescriptionAttribute), false)
            .Cast<System.ComponentModel.DescriptionAttribute>().Single().Description;
        Assert.That(decline, Does.Contain("for any reason at all").And.Contain("never left unanswered").And.Contain("in a loop"));
    }

    [Test]
    public void The_request_event_is_read_from_tawk()
    {
        var frame = (ControlEventFrame)new ControlLineCodec().Decode(
            $$"""{"evt":"summary_wanted","chat":{"jid":"27820000000@s.whatsapp.net","name":"Mom"},"message":{{Samples.Message}},"max_chars":350}""")!;

        var wanted = (SummaryWantedEvent)frame.Event;
        Assert.Multiple(() =>
        {
            Assert.That(wanted.Chat.Name, Is.EqualTo("Mom"));
            Assert.That(wanted.Message.Id, Is.EqualTo("3EB0C2A1F0"));
            Assert.That(wanted.MaxChars, Is.EqualTo(350));
        });
    }

    [Test]
    public void What_the_user_writes_in_the_owners_chat_is_read_from_tawk()
    {
        var frame = (ControlEventFrame)new ControlLineCodec().Decode(
            $$"""{"evt":"owner_message","chat":{"jid":"27830000000@s.whatsapp.net","name":"You"},"message":{{Samples.Message}}}""")!;

        var owner = (OwnerMessageEvent)frame.Event;
        Assert.Multiple(() =>
        {
            Assert.That(owner.Chat.Jid, Is.EqualTo("27830000000@s.whatsapp.net"));
            Assert.That(owner.Message.Id, Is.EqualTo("3EB0C2A1F0"));
            Assert.That(OwnerMessageText.For("  "), Does.EndWith("(no text)"));
            Assert.That(OwnerMessageText.For("send Mom my ETA"), Does.StartWith("The user's own message from the owner's chat").And.EndWith("\nsend Mom my ETA"));
        });
    }
}
