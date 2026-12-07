using QMM.Core.Library.Models;

namespace QMM.App.ModUpdates.Abstractions;

/// <summary>
/// Reinstalls mods through the update path (spec "Mod updates"), tracked as an operation and shown in the download
/// strip; asks the library to scan again when a mod changed and reports failures and warnings at the end.
/// </summary>
public interface IModUpdateRun
{
    /// <summary>
    /// Updates <paramref name="mods" /> under the tracked step <paramref name="activity" /> ("Updating mods"). A
    /// cancellation still refreshes the library and is passed on.
    /// </summary>
    Task RunAsync(
        IReadOnlyList<InstalledMod> mods,
        string activity,
        IProgress<string>? progress,
        CancellationToken cancellationToken);
}