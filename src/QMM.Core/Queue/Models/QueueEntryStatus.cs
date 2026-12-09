namespace QMM.Core.Queue.Models;

/// <summary>
/// The badge of a queue entry (spec "Download queue").
/// </summary>
public enum QueueEntryStatus
{
    /// <summary>
    /// Waiting for "Download queue".
    /// </summary>
    Queued,

    /// <summary>
    /// The item is already in the mods folder.
    /// </summary>
    Installed,

    /// <summary>
    /// The item is installed, and the queued version is newer than the installed one.
    /// </summary>
    UpdateAvailable,

    /// <summary>
    /// The item is installed and pinned, so "Download queue" keeps its copy and drops the entry.
    /// </summary>
    Pinned,

    /// <summary>
    /// The last download or install failed; the entry's error says why.
    /// </summary>
    Failed,

    /// <summary>
    /// The running download will get to the entry (<see cref="QueueEntryActivity.Waiting" />).
    /// </summary>
    Waiting,

    /// <summary>
    /// The running download is downloading or installing the entry (<see cref="QueueEntryActivity.Downloading" />).
    /// </summary>
    Downloading,
}