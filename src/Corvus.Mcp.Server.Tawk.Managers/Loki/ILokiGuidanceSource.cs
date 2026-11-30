using Corvus.Mcp.Server.Tawk.Core;

namespace Corvus.Mcp.Server.Tawk.Managers.Loki;

/// <summary>The Loki persona section for a chat or for statuses. A helper the managers share, not a manager.</summary>
public interface ILokiGuidanceSource
{
    Task<string> ForChatAsync(ChatSummary chat, CancellationToken cancellationToken);

    Task<string> ForStatusAsync(CancellationToken cancellationToken);
}
