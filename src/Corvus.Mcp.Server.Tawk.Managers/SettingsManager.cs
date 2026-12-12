using System.Text.Json;
using System.Text.Json.Nodes;
using Corvus.Mcp.Server.Tawk.Core;
using Corvus.Mcp.Server.Tawk.ResourceAccess;

namespace Corvus.Mcp.Server.Tawk.Managers;

public sealed class SettingsManager(ITawkControl control, IConfirmationGate gate) : ISettingsManager
{
    public async Task<string> GetSettingsAsync(string? section, CancellationToken cancellationToken)
    {
        var all = await control.RequestAsync("get_settings", null, cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(section)
            || all.ValueKind != JsonValueKind.Object
            || !all.TryGetProperty("settings", out var list)
            || list.ValueKind != JsonValueKind.Array)
        {
            return WriteResults.Json(all);
        }

        var wanted = section.Trim();
        var settings = list.EnumerateArray().ToList();
        var kept = settings.Where(s => string.Equals(WriteResults.String(s, "section"), wanted, StringComparison.OrdinalIgnoreCase)).ToList();
        if (kept.Count == 0)
        {
            var sections = settings.Select(s => WriteResults.String(s, "section")).OfType<string>().Distinct(StringComparer.Ordinal);
            throw new TawkControlException($"tawk has no settings section \"{wanted}\". Its sections: {string.Join(", ", sections)}.");
        }

        return WriteResults.Json(JsonSerializer.SerializeToElement(new { settings = kept }));
    }

    public async Task<string> SetSettingAsync(string section, string key, string value, WriteContext context, CancellationToken cancellationToken) =>
        WriteResults.Describe(
            await gate.ExecuteAsync(
                "set_setting",
                new JsonObject { ["section"] = section, ["key"] = key, ["value"] = value },
                context.Confirmation,
                context.OnApprovalWaiting,
                cancellationToken).ConfigureAwait(false),
            r => $"{section}.{key} is now {WriteResults.String(r, "value") ?? value}.");

    public async Task<string> ListThemesAsync(CancellationToken cancellationToken) =>
        WriteResults.Json(await control.RequestAsync("list_themes", null, cancellationToken).ConfigureAwait(false));
}
