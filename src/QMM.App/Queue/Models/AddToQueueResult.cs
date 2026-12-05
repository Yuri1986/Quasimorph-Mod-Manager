using QMM.Core.Queue.Models;

namespace QMM.App.Queue.Models;

/// <summary>
/// What Add by link or ID did.
/// </summary>
/// <param name="Notice">A short notice for the download strip (what was added, what was already queued).</param>
/// <param name="DownloadNow">Whether the user chose "Add and download all", so the queue downloads next.</param>
/// <param name="AddedWorkshopEntries">The Workshop entries this add put in the queue, for the Required items check.</param>
public sealed record AddToQueueResult(string Notice, bool DownloadNow, IReadOnlyList<QueueEntry>? AddedWorkshopEntries = null);