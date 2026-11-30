namespace Corvus.Mcp.Server.Tawk.Engines.Loki;

/// <summary>Which of corvus-loki's audiences a chat is.</summary>
public interface ILokiAudienceMapper
{
    string ForChat(bool isGroup, IReadOnlyList<string> categories);

    string ForStatus();
}
