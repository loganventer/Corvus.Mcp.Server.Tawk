using Corvus.Mcp.Server.Tawk.Core.Loki;
using Corvus.Mcp.Server.Tawk.ResourceAccess.Loki;

namespace Corvus.Mcp.Server.Tawk.Tests.Fakes;

/// <summary>Answers every persona request with a set guidance and records what was asked.</summary>
public sealed class FakeLokiPersonaAccess : ILokiPersonaAccess
{
    public LokiPersonaGuidance Answer { get; set; } = new(true, "GLaDOS", ["Speak as the persona GLaDOS.", "No emojis."], null, null);

    public List<(string Channel, string Audience, string? Contact)> Asked { get; } = [];

    public Task<LokiPersonaGuidance> GetAsync(string channel, string audience, string? contact, CancellationToken cancellationToken)
    {
        Asked.Add((channel, audience, contact));
        return Task.FromResult(Answer);
    }
}
