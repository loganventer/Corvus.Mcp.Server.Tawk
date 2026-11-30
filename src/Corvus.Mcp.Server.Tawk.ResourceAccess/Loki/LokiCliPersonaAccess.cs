using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;
using Corvus.Mcp.Server.Tawk.Core.Loki;

namespace Corvus.Mcp.Server.Tawk.ResourceAccess.Loki;

/// <summary>
/// Runs corvus-loki's loki command (`loki persona --channel C --audience A [--contact K] --json`) without a shell, each argument on its
/// own, within a time limit. Exit 0 is the persona; 3 is Loki not running; a missing command or a timeout is not available either.
/// </summary>
public sealed class LokiCliPersonaAccess(string lokiPath, TimeSpan timeout) : ILokiPersonaAccess
{
    public async Task<LokiPersonaGuidance> GetAsync(string channel, string audience, string? contact, CancellationToken cancellationToken)
    {
        var start = new ProcessStartInfo(lokiPath) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
        foreach (var argument in Arguments(channel, audience, contact))
        {
            start.ArgumentList.Add(argument);
        }

        using var process = new Process { StartInfo = start };
        try
        {
            process.Start();
        }
        catch (Win32Exception)
        {
            return Unavailable("corvus-loki's loki command was not found, so no persona was loaded.");
        }

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(timeout);
        try
        {
            var output = process.StandardOutput.ReadToEndAsync(limit.Token);
            var error = process.StandardError.ReadToEndAsync(limit.Token);
            await process.WaitForExitAsync(limit.Token).ConfigureAwait(false);
            var text = await output.ConfigureAwait(false);
            await error.ConfigureAwait(false);
            return process.ExitCode switch
            {
                0 => Parse(text),
                3 => Unavailable("corvus-loki is not running, so no persona was loaded."),
                _ => Unavailable("corvus-loki refused the persona request."),
            };
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            process.Kill(true);
            return Unavailable("corvus-loki did not answer in time, so no persona was loaded.");
        }
    }

    private static List<string> Arguments(string channel, string audience, string? contact)
    {
        var arguments = new List<string> { "persona", "--channel", channel, "--audience", audience, "--json" };
        if (!string.IsNullOrWhiteSpace(contact))
        {
            arguments.AddRange(["--contact", contact]);
        }

        return arguments;
    }

    private static LokiPersonaGuidance Parse(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            var guidance = root.TryGetProperty("guidance", out var lines) && lines.ValueKind == JsonValueKind.Array
                ? lines.EnumerateArray().Select(line => line.GetString()).OfType<string>().ToList()
                : [];
            var label = root.TryGetProperty("disclosureLabel", out var kind) && kind.GetString() == "AiWritten"
                ? root.TryGetProperty("labelText", out var text) && text.GetString() is { Length: > 0 } words ? words : "AI"
                : null;
            return new LokiPersonaGuidance(true, root.TryGetProperty("personaName", out var name) ? name.GetString() : null, guidance, label, null);
        }
        catch (JsonException)
        {
            return Unavailable("corvus-loki answered with something that is not a persona.");
        }
    }

    private static LokiPersonaGuidance Unavailable(string note) => new(false, null, [], null, note);
}
