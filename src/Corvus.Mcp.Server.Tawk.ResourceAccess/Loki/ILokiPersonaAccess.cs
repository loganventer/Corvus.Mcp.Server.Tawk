using Corvus.Mcp.Server.Tawk.Core.Loki;

namespace Corvus.Mcp.Server.Tawk.ResourceAccess.Loki;

/// <summary>Asks corvus-loki for the persona to write with on a channel, for an audience and a contact.</summary>
public interface ILokiPersonaAccess
{
    Task<LokiPersonaGuidance> GetAsync(string channel, string audience, string? contact, CancellationToken cancellationToken);
}
