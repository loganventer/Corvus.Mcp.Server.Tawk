using Corvus.Mcp.Server.Tawk.Core.Loki;
using Corvus.Mcp.Server.Tawk.Engines.Loki;

namespace Corvus.Mcp.Server.Tawk.Tests.Engines;

public class LokiAudienceMapperTests
{
    private readonly LokiAudienceMapper _mapper = new();

    [Test]
    public void Maps_groups_family_friends_and_statuses()
    {
        Assert.Multiple(() =>
        {
            Assert.That(_mapper.ForChat(true, []), Is.EqualTo("group"));
            Assert.That(_mapper.ForChat(false, ["Family"]), Is.EqualTo("family"));
            Assert.That(_mapper.ForChat(false, ["familie/ma"]), Is.EqualTo("family"));
            Assert.That(_mapper.ForChat(false, ["work"]), Is.EqualTo("friend"));
            Assert.That(_mapper.ForChat(false, []), Is.EqualTo("friend"));
            Assert.That(_mapper.ForStatus(), Is.EqualTo("public"));
        });
    }

    [Test]
    public void Formats_the_guidance_with_the_label_and_says_when_loki_is_down()
    {
        var formatter = new LokiGuidanceFormatter();

        var shown = formatter.Format(new LokiPersonaGuidance(true, "GLaDOS", ["No emojis."], "- GLaDOS", null));
        var down = formatter.Format(new LokiPersonaGuidance(false, null, [], null, "corvus-loki is not running, so no persona was loaded."));

        Assert.Multiple(() =>
        {
            Assert.That(shown, Does.Contain("Persona from corvus-loki (GLaDOS)").And.Contain("- No emojis.").And.Contain("\"- GLaDOS\""));
            Assert.That(down, Does.Contain("corvus-loki is not running"));
        });
    }
}
