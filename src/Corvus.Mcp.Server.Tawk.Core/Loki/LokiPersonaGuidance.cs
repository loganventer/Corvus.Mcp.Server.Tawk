namespace Corvus.Mcp.Server.Tawk.Core.Loki;

/// <summary>
/// The persona corvus-loki compiled for one chat or for statuses: its name, the guidance lines (most important first) and the AI-written
/// label the reply needs, if any. Available is false when Loki could not be asked; Note then says why.
/// </summary>
public sealed record LokiPersonaGuidance(bool Available, string? PersonaName, IReadOnlyList<string> Guidance, string? LabelText, string? Note);
