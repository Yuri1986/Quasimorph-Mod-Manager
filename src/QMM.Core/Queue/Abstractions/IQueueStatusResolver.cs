using QMM.Core.Library.Models;
using QMM.Core.Queue.Models;

namespace QMM.Core.Queue.Abstractions;

/// <summary>
/// Chooses the badge of a queue entry from the running download, the entry and the mods folder.
/// </summary>
public interface IQueueStatusResolver
{
    /// <summary>
    /// Raised when a badge may have changed although neither the queue nor the mods did: an entry started or stopped
    /// downloading. Raised on the thread that changed it.
    /// </summary>
    event EventHandler? Changed;

    /// <summary>
    /// Waiting or Downloading while the running download works on the entry (<see cref="IQueueActivity" />);
    /// otherwise Failed when the entry has an error; otherwise, when a folder in <paramref name="mods" /> is the same
    /// item (its Workshop ID), Pinned when that copy is pinned, Update available when its recorded <c>timeUpdated</c>
    /// is older than the entry's, or else Installed; otherwise Queued.
    /// </summary>
    QueueEntryStatus Resolve(QueueEntry entry, IReadOnlyList<InstalledMod> mods);
}