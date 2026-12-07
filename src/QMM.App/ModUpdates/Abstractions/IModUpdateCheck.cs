using QMM.Core.ModUpdates.Models;

namespace QMM.App.ModUpdates.Abstractions;

/// <summary>
/// One mod update check (spec "Mod updates"): a fresh library scan, the check, the versions remembered for the library,
/// and its errors reported (a dialog from the menu, a status-bar note at startup, which the next successful check
/// removes).
/// </summary>
public interface IModUpdateCheck
{
    /// <summary>
    /// Scans and checks. <paramref name="loud" /> shows errors in a dialog; otherwise they become a status-bar note.
    /// </summary>
    /// <returns>The check's result, or <see langword="null" /> when the scan or the check failed (already reported).
    /// </returns>
    Task<ModUpdateCheckResult?> CheckAsync(bool loud, IProgress<string>? progress, CancellationToken cancellationToken);
}