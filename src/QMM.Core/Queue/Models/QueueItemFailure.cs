namespace QMM.Core.Queue.Models;

/// <summary>
/// A queued item that couldn't be downloaded or installed; it stays in the queue as Failed.
/// </summary>
/// <param name="Title">The item's title.</param>
/// <param name="Error">Why it failed.</param>
public sealed record QueueItemFailure(string Title, string Error);