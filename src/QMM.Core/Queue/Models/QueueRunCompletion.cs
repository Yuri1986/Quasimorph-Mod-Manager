namespace QMM.Core.Queue.Models;

/// <summary>
/// How a run of the download queue ended.
/// </summary>
public enum QueueRunCompletion
{
    /// <summary>
    /// Every entry of the run was handled.
    /// </summary>
    Finished,

    /// <summary>
    /// The caller cancelled the run: the result holds what it did before that, and the other entries stay queued.
    /// </summary>
    Cancelled,
}