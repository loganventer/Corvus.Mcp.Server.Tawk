using Corvus.Mcp.Server.Tawk.Core;
using Corvus.Mcp.Server.Tawk.Engines.Loki;
using Corvus.Mcp.Server.Tawk.ResourceAccess.Loki;

namespace Corvus.Mcp.Server.Tawk.Managers.Loki;

/// <summary>Maps the chat to Loki's audience, asks Loki on the whatsapp or status channel with the chat's name as the contact, and formats the answer.</summary>
public sealed class LokiGuidanceSource(ILokiPersonaAccess loki, IChatCategories categories, ILokiAudienceMapper audiences, ILokiGuidanceFormatter formatter) : ILokiGuidanceSource
{
    public async Task<string> ForChatAsync(ChatSummary chat, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(chat);
        var audience = audiences.ForChat(chat.IsGroup, await categories.ForAsync(chat.Jid, cancellationToken).ConfigureAwait(false));
        return formatter.Format(await loki.GetAsync("whatsapp", audience, chat.Name, cancellationToken).ConfigureAwait(false));
    }

    public async Task<string> ForStatusAsync(CancellationToken cancellationToken) =>
        formatter.Format(await loki.GetAsync("status", audiences.ForStatus(), null, cancellationToken).ConfigureAwait(false));
}
