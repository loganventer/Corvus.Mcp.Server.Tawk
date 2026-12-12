using Corvus.Mcp.Server.Tawk.Core;

namespace Corvus.Mcp.Server.Tawk.Managers;

/// <summary>The receipts one person sent in one chat close together, oldest first, and the one line that tells of them all.</summary>
public sealed record ReadReceiptBatch(IReadOnlyList<ReadEvent> Reads, string Text)
{
    public ReadEvent Latest => Reads[^1];
}
