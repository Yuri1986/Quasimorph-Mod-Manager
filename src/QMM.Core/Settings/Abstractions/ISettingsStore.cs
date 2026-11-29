using QMM.Core.Settings.Models;
using QMM.Core.Storage.Exceptions;

namespace QMM.Core.Settings.Abstractions;

/// <summary>
/// Changes <c>&lt;AppData&gt;/settings.json</c>. After each save the configuration is reloaded, so
/// <c>IOptionsMonitor&lt;QmmSettings&gt;</c> sees the new values.
/// </summary>
public interface ISettingsStore
{
    /// <summary>
    /// Returns what the file holds (not the layered values). A missing or corrupt file gives an empty
    /// <see cref="SettingsFile" />.
    /// </summary>
    /// <exception cref="JsonFileVersionTooNewException">A newer QMM wrote the file.</exception>
    Task<SettingsFile> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads the file, applies <paramref name="change" />, saves atomically and reloads the configuration. Unknown
    /// keys are kept, and environment or command-line overrides are never written. Updates run one at a time.
    /// </summary>
    /// <exception cref="JsonFileVersionTooNewException">A newer QMM wrote the file; it is left untouched.</exception>
    Task UpdateAsync(Func<SettingsFile, SettingsFile> change, CancellationToken cancellationToken = default);
}