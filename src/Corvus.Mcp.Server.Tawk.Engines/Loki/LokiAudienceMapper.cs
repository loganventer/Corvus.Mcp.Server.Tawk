namespace Corvus.Mcp.Server.Tawk.Engines.Loki;

/// <summary>A group chat is a group; a contact in a family category (family, familie) is family; anyone else is a friend; statuses are public.</summary>
public sealed class LokiAudienceMapper : ILokiAudienceMapper
{
    private static readonly string[] FamilyWords = ["family", "familie"];

    public string ForChat(bool isGroup, IReadOnlyList<string> categories)
    {
        ArgumentNullException.ThrowIfNull(categories);
        if (isGroup)
        {
            return "group";
        }

        return categories.Any(category => FamilyWords.Any(word => category.Contains(word, StringComparison.OrdinalIgnoreCase))) ? "family" : "friend";
    }

    public string ForStatus() => "public";
}
