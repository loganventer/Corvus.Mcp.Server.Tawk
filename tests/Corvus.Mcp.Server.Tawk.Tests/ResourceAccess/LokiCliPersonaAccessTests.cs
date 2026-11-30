using Corvus.Mcp.Server.Tawk.ResourceAccess.Loki;

namespace Corvus.Mcp.Server.Tawk.Tests.ResourceAccess;

[Platform(Exclude = "Win")]
[NonParallelizable]
[System.Runtime.Versioning.UnsupportedOSPlatform("windows")]
public class LokiCliPersonaAccessTests
{
    private string _folder = null!;

    [SetUp]
    public void SetUp()
    {
        _folder = Path.Combine(Path.GetTempPath(), "tawk-loki", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_folder);
    }

    [TearDown]
    public void TearDown() => Directory.Delete(_folder, true);

    [Test]
    public async Task Exit_zero_gives_the_persona_and_its_label()
    {
        var loki = Script(0, "{\"personaName\":\"GLaDOS\",\"guidance\":[\"No emojis.\"],\"disclosureLabel\":\"AiWritten\",\"labelText\":\"- GLaDOS\"}");

        var guidance = await new LokiCliPersonaAccess(loki, TimeSpan.FromSeconds(10)).GetAsync("whatsapp", "friend", "Charlene Smit", CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(guidance.Available, Is.True);
            Assert.That(guidance.PersonaName, Is.EqualTo("GLaDOS"));
            Assert.That(guidance.Guidance, Is.EqualTo(new[] { "No emojis." }));
            Assert.That(guidance.LabelText, Is.EqualTo("- GLaDOS"));
        });
    }

    [Test]
    public async Task Exit_three_is_not_running()
    {
        var guidance = await new LokiCliPersonaAccess(Script(3, ""), TimeSpan.FromSeconds(10)).GetAsync("status", "public", null, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(guidance.Available, Is.False);
            Assert.That(guidance.Note, Does.Contain("not running"));
        });
    }

    [Test]
    public async Task Arguments_go_one_by_one_without_a_shell()
    {
        var log = Path.Combine(_folder, "args.txt");
        var script = Path.Combine(_folder, "loki-args");
        File.WriteAllText(script, $"#!/bin/sh\nfor a in \"$@\"; do echo \"$a\" >> '{log}'; done\necho '{{}}'\n");
        File.SetUnixFileMode(script, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

        await new LokiCliPersonaAccess(script, TimeSpan.FromSeconds(10)).GetAsync("whatsapp", "family", "Ma; rm -rf /", CancellationToken.None);

        Assert.That(File.ReadAllLines(log), Does.Contain("Ma; rm -rf /"));
    }

    private string Script(int exitCode, string output)
    {
        var script = Path.Combine(_folder, $"loki{exitCode}");
        File.WriteAllText(script, $"#!/bin/sh\necho '{output}'\nexit {exitCode}\n");
        File.SetUnixFileMode(script, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        return script;
    }
}
