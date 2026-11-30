namespace Corvus.Mcp.Server.Tawk.ResourceAccess.Loki;

/// <summary>With memory off there are no categories: every one-to-one chat counts as a friend.</summary>
public sealed class NoChatCategories : IChatCategories
{
    public Task<IReadOnlyList<string>> ForAsync(string jid, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<string>>([]);
}
