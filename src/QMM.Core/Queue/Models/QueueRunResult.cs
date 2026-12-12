using QMM.Core.Installation.Models;

namespace QMM.Core.Queue.Models;

/// <summary>
/// What one run of the download queue did.
/// </summary>
/// <param name="Installed">The titles of the items installed (they left the queue).</param>
/// <param name="Failures">The items that failed (they stay in the queue as Failed).</param>
/// <param name="Cancelled">The titles of the items whose duplicate check the user cancelled (they stay queued).</param>
/// <param name="Warnings">The installer's warnings, for example missing dependencies or "not in the load order".</param>
public sealed record QueueRunResult(
    IReadOnlyList<string> Installed,
    IReadOnlyList<InstallFailure> Failures,
    IReadOnlyList<string> Cancelled,
    IReadOnlyList<string> Warnings)
{
    /// <summary>
    /// The result of a run with nothing to do.
    /// </summary>
    public static readonly QueueRunResult Empty = new([], [], [], []);
}