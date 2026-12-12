using Corvus.Mcp.Server.Tawk.Core;

namespace Corvus.Mcp.Server.Tawk.Managers;

public interface ISettingsManager
{
    /// <summary>tawk's settings as JSON; with a section, only that section's.</summary>
    Task<string> GetSettingsAsync(string? section, CancellationToken cancellationToken);

    Task<string> SetSettingAsync(string section, string key, string value, WriteContext context, CancellationToken cancellationToken);

    Task<string> ListThemesAsync(CancellationToken cancellationToken);
}
