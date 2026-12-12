using Corvus.Mcp.Server.Tawk.Core;
using Corvus.Mcp.Server.Tawk.Engines;

namespace Corvus.Mcp.Server.Tawk.Managers;

/// <summary>
/// Holds a chat's first read receipt from someone for <see cref="Window"/>, adding the ones that follow, then gives them back as one batch.
/// A batch is per account, chat and reader, so receipts from different chats or people never merge.
/// </summary>
public sealed class ReadReceiptBatcher(IDelay delay, INotificationFormatter notification) : IReadReceiptBatcher
{
    public static readonly TimeSpan Window = TimeSpan.FromSeconds(3);

    private readonly Lock _gate = new();
    private readonly Dictionary<string, List<ReadEvent>> _pending = new(StringComparer.Ordinal);

    public Task<ReadReceiptBatch>? Add(ReadEvent read, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(read);
        var key = string.Join('\u001f', read.Account?.Id.ToString(System.Globalization.CultureInfo.InvariantCulture), read.Chat.Jid, read.Reader.Jid);
        lock (_gate)
        {
            if (_pending.TryGetValue(key, out var open))
            {
                open.Add(read);
                return null;
            }

            _pending[key] = [read];
        }

        return CollectAsync(key, cancellationToken);
    }

    private async Task<ReadReceiptBatch> CollectAsync(string key, CancellationToken cancellationToken)
    {
        try
        {
            await delay.DelayAsync(Window, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            lock (_gate)
            {
                _pending.Remove(key);
            }

            throw;
        }

        List<ReadEvent> reads;
        lock (_gate)
        {
            reads = _pending[key];
            _pending.Remove(key);
        }

        var latest = reads[^1];
        var text = reads.Count == 1
            ? notification.Read(latest.Chat, latest.MessageId, latest.Reader)
            : notification.ReadMany(latest.Chat, reads.Count, latest.Reader);
        return new ReadReceiptBatch(reads, text);
    }
}
