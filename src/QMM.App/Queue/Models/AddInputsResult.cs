using QMM.Core.Queue.Models;

namespace QMM.App.Queue.Models;

/// <summary>
/// What queueing already classified input did.
/// </summary>
/// <param name="Notice">A short notice for the queue panel.</param>
/// <param name="AddedWorkshopEntries">The Workshop entries this call put in the queue (not those already queued).</param>
public sealed record AddInputsResult(string Notice, IReadOnlyList<QueueEntry> AddedWorkshopEntries);