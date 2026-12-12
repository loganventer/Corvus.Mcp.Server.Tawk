using Corvus.Mcp.Server.Tawk.Core;
using Corvus.Mcp.Server.Tawk.Tests.Fakes;

namespace Corvus.Mcp.Server.Tawk.Tests.Managers;

public class SettingsManagerTests
{
    private const string Settings =
        """{"settings":[{"section":"transcription","key":"auto","value":"on"},{"section":"notifications","key":"sound","value":"off"},{"section":"transcription","key":"model","value":"large"}]}""";

    private readonly TestParts _parts = new();

    [Test]
    public async Task Without_a_section_every_setting_comes_back()
    {
        _parts.Control.Answer("get_settings", Settings);

        var text = await _parts.Settings.GetSettingsAsync(null, CancellationToken.None);

        Assert.That(text, Is.EqualTo(Settings));
    }

    [Test]
    public async Task A_section_keeps_only_its_own_settings()
    {
        _parts.Control.Answer("get_settings", Settings);

        var text = await _parts.Settings.GetSettingsAsync(" Transcription ", CancellationToken.None);

        Assert.That(text, Is.EqualTo(
            """{"settings":[{"section":"transcription","key":"auto","value":"on"},{"section":"transcription","key":"model","value":"large"}]}"""));
    }

    [Test]
    public void An_unknown_section_names_the_sections_there_are()
    {
        _parts.Control.Answer("get_settings", Settings);

        var refused = Assert.ThrowsAsync<TawkControlException>(() => _parts.Settings.GetSettingsAsync("sounds", CancellationToken.None));

        Assert.That(refused!.Message, Does.Contain("no settings section \"sounds\"").And.Contain("transcription, notifications"));
    }
}
