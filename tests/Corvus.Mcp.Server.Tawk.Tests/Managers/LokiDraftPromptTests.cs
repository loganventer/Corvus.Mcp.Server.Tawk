using Corvus.Mcp.Server.Tawk.Core.Loki;
using Corvus.Mcp.Server.Tawk.Tests.Fakes;

namespace Corvus.Mcp.Server.Tawk.Tests.Managers;

public class LokiDraftPromptTests
{
    private static string Page(bool isGroup) =>
        $$"""{"chat":{"jid":"27820000000@s.whatsapp.net","name":"Ma","is_group":{{(isGroup ? "true" : "false")}},"unread":0,"unread_mention":false,"muted":false,"pinned":false,"archived":false,"last_ts":0},"messages":[],"next_before":0}""";

    [Test]
    public async Task The_draft_prompt_carries_the_loki_section_next_to_tawks_own_voice()
    {
        var parts = new TestParts();
        parts.Control.Answer("read_messages", Page(false));

        var prompt = await parts.Reading.DraftReplyPromptAsync("Ma", CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(prompt, Does.Contain("Persona from corvus-loki (GLaDOS)").And.Contain("Write in my voice"));
            Assert.That(parts.Loki.Asked.Single(), Is.EqualTo(("whatsapp", "friend", (string?)"Ma")));
        });
    }

    [Test]
    public async Task With_loki_down_the_prompt_says_so()
    {
        var parts = new TestParts();
        parts.Control.Answer("read_messages", Page(true));
        parts.Loki.Answer = new LokiPersonaGuidance(false, null, [], null, "corvus-loki is not running, so no persona was loaded.");

        var prompt = await parts.Reading.DraftReplyPromptAsync("Ma", CancellationToken.None);

        Assert.That(prompt, Does.Contain("corvus-loki is not running"));
    }

    [Test]
    public async Task Without_a_chat_the_guidance_is_for_a_status()
    {
        var parts = new TestParts();

        await parts.Reading.LokiGuidanceAsync(null, CancellationToken.None);

        Assert.That(parts.Loki.Asked.Single(), Is.EqualTo(("status", "public", (string?)null)));
    }
}
