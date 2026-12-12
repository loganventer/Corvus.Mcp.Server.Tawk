using Corvus.Mcp.Server.Tawk.Core;

namespace Corvus.Mcp.Server.Tawk.Managers;

/// <summary>Gathers the read receipts one person sends in one chat within a short window, so an agent hears of them once.</summary>
public interface IReadReceiptBatcher
{
    /// <summary>
    /// Adds a receipt. The first of a batch gets a task that ends, after the window, with every receipt the batch gathered;
    /// the receipts that join it get null.
    /// </summary>
    Task<ReadReceiptBatch>? Add(ReadEvent read, CancellationToken cancellationToken);
}
