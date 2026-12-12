using Corvus.Mcp.Server.Tawk.Core;

namespace Corvus.Mcp.Server.Tawk.Tests.Fakes;

/// <summary>A wait that lasts until the test opens it; opening it runs what waited at once, on the test's own thread.</summary>
public sealed class GateDelay : IDelay
{
    private readonly TaskCompletionSource _open = new();

    public int Waits { get; private set; }

    public Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
        Waits++;
        return _open.Task;
    }

    public void Open() => _open.SetResult();
}
