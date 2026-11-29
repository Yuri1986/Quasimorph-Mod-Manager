using QMM.Core.Library.Models;
using QMM.Core.Queue.Models;

namespace QMM.Core.Queue.Abstractions;

/// <summary>
/// Chooses the badge of a queue entry from the entry and the mods folder.
/// </summary>
public interface IQueueStatusResolver
{
    /// <summary>
    /// Failed when the entry has an error; otherwise Installed when a folder in <paramref name="mods" /> is the same
    /// item (its Workshop ID), or Update available when that folder's recorded <c>timeUpdated</c> is older than the
    /// entry's; otherwise Queued.
    /// </summary>
    QueueEntryStatus Resolve(QueueEntry entry, IReadOnlyList<InstalledMod> mods);
}