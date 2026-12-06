using QMM.Core.Installation.Models;

namespace QMM.Core.ModUpdates.Models;

/// <summary>
/// What one update (or sync) run did.
/// </summary>
/// <param name="Updated">The titles of the mods reinstalled.</param>
/// <param name="Failures">The mods that failed; they keep their old version.</param>
/// <param name="Cancelled">The titles of the mods whose update the user cancelled (a duplicate check, a file choice
/// or the mod picker).</param>
/// <param name="Warnings">The installer's warnings, for example missing dependencies.</param>
public sealed record ModUpdateResult(
    IReadOnlyList<string> Updated,
    IReadOnlyList<InstallFailure> Failures,
    IReadOnlyList<string> Cancelled,
    IReadOnlyList<string> Warnings)
{
    /// <summary>
    /// The result of a run with nothing to do.
    /// </summary>
    public static readonly ModUpdateResult Empty = new([], [], [], []);
}