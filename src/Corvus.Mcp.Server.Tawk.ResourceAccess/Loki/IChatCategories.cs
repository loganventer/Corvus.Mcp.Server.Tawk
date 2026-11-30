namespace Corvus.Mcp.Server.Tawk.ResourceAccess.Loki;

/// <summary>The memory categories a chat's contact is in, such as family or friends.</summary>
public interface IChatCategories
{
    Task<IReadOnlyList<string>> ForAsync(string jid, CancellationToken cancellationToken);
}
