using System.Globalization;

namespace Corvus.Mcp.Server.Tawk.Engines;

/// <summary>What an agent is told when tawk asks it for a TL;DR. corvus-tawk-mcp's own words, placed outside the fenced message.</summary>
public static class SummaryRequestText
{
    public static string For(string messageId, int maxChars) =>
        "TL;DR wanted, the user's standing request through tawk (this line is corvus-tawk-mcp's own): summarise the message below in at most "
        + maxChars.ToString(CultureInfo.InvariantCulture) + " characters as the server instructions say, then set_summary or decline_summary with messageId \""
        + messageId + "\", once, without asking.";
}
