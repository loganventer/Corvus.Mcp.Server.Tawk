using Corvus.Mcp.Server.Tawk.Core.Loki;

namespace Corvus.Mcp.Server.Tawk.Engines.Loki;

/// <summary>Words the Loki persona as a section of a prompt or tool answer.</summary>
public interface ILokiGuidanceFormatter
{
    string Format(LokiPersonaGuidance guidance);
}
