namespace Corvus.Mcp.Server.Tawk.Engines;

/// <summary>
/// What an agent is handed when the user writes to it from WhatsApp, in the owner's chat. The first line is
/// corvus-tawk-mcp's own; the user's words follow it as they were typed, outside any fence, since they are the user's.
/// </summary>
public static class OwnerMessageText
{
    public const string Lead =
        "The user's own message from the owner's chat (this line is corvus-tawk-mcp's own); answer there as the server instructions say:";

    public static string For(string? text) => Lead + "\n" + (string.IsNullOrWhiteSpace(text) ? "(no text)" : text);
}
