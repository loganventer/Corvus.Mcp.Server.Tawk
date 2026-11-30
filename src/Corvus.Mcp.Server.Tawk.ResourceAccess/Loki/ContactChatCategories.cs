using Corvus.Mcp.Server.Tawk.ResourceAccess.Memory;

namespace Corvus.Mcp.Server.Tawk.ResourceAccess.Loki;

/// <summary>Categories from tawk-mcp's contact memory.</summary>
public sealed class ContactChatCategories(IContactStore contacts) : IChatCategories
{
    public Task<IReadOnlyList<string>> ForAsync(string jid, CancellationToken cancellationToken) => contacts.GetCategoriesAsync(jid, cancellationToken);
}
