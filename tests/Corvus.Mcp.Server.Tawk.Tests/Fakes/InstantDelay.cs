using Corvus.Mcp.Server.Tawk.Core;

namespace Corvus.Mcp.Server.Tawk.Tests.Fakes;

/// <summary>A wait that is over at once, so each read receipt is a batch of its own.</summary>
public sealed class InstantDelay : IDelay
{
    public Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken) => Task.CompletedTask;
}
