using QMM.App.Shell.Models;
using QMM.Core.Library.Models;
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
    /// Scans and checks. From the menu errors show in a dialog; at startup they become a status-bar note.
    /// </summary>
    /// <returns>The check's result, or <see langword="null" /> when the scan or the check failed (already reported).
    /// </returns>
    Task<ModUpdateCheckResult?> CheckAsync(CheckTrigger trigger, IProgress<string>? progress, CancellationToken cancellationToken);

    /// <summary>
    /// Checks only <paramref name="mods" />, without a scan (a GitHub mod just unpinned). What the check finds is
    /// remembered for these mods only; errors are reported as for <paramref name="trigger" />.
    /// </summary>
    /// <returns>The check's result, or <see langword="null" /> when the check failed (already reported).</returns>
    Task<ModUpdateCheckResult?> CheckModsAsync(
        IReadOnlyList<InstalledMod> mods,
        CheckTrigger trigger,
        IProgress<string>? progress,
        CancellationToken cancellationToken);
}