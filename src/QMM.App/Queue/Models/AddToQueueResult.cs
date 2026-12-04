namespace QMM.App.Queue.Models;

/// <summary>
/// What Add by link or ID did.
/// </summary>
/// <param name="Notice">A short notice for the download strip (what was added, what was already queued).</param>
/// <param name="DownloadNow">Whether the user chose "Add and download all", so the queue downloads next.</param>
public sealed record AddToQueueResult(string Notice, bool DownloadNow);