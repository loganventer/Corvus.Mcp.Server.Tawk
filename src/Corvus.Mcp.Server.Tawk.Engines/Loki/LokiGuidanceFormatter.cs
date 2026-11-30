using System.Text;
using Corvus.Mcp.Server.Tawk.Core.Loki;

namespace Corvus.Mcp.Server.Tawk.Engines.Loki;

/// <summary>
/// The persona from corvus-loki, kept apart from tawk's own voice guidance: its lines in order and the AI-written label, or one line saying
/// Loki was not available.
/// </summary>
public sealed class LokiGuidanceFormatter : ILokiGuidanceFormatter
{
    public string Format(LokiPersonaGuidance guidance)
    {
        ArgumentNullException.ThrowIfNull(guidance);
        if (!guidance.Available)
        {
            return "Persona from corvus-loki: " + (guidance.Note ?? "not available") + " Follow tawk's own voice guidance alone.";
        }

        var text = new StringBuilder("Persona from corvus-loki (").Append(guidance.PersonaName ?? "unnamed")
            .Append("). Follow it together with tawk's own voice guidance for this chat; the first lines matter most:\n");
        foreach (var line in guidance.Guidance)
        {
            text.Append("- ").Append(line).Append('\n');
        }

        if (guidance.LabelText is { } label)
        {
            text.Append("This reply must carry the AI-written label \"").Append(label).Append("\".\n");
        }

        return text.ToString().TrimEnd();
    }
}
