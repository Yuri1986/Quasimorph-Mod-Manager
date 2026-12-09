namespace QMM.Core.Queue.Models;

/// <summary>
/// What "Download and install" is doing with a queue entry while it runs. Not saved: it lasts only for the run.
/// </summary>
public enum QueueEntryActivity
{
    /// <summary>
    /// The entry is part of the run and waits for its turn.
    /// </summary>
    Waiting,

    /// <summary>
    /// The entry is being downloaded (and then installed).
    /// </summary>
    Downloading,
}