using QMM.App.Queue.Models;
using QMM.Core.Queue.Models;

namespace QMM.App.Queue.Abstractions;

/// <summary>
/// Add mod → By link or ID (spec "Adding mods"): the operation guard, the dialog, Steam's details for the titles, and the
/// queue. Errors are shown, not thrown.
/// </summary>
public interface IAddToQueueWorkflow
{
    /// <summary>
    /// Checks the Add from Workshop operation's settings, asks for IDs or URLs and queues the usable ones. Lines that
    /// couldn't be queued are listed in a dialog with their reasons.
    /// </summary>
    /// <returns>A short notice for the download strip and whether to download now, or <see langword="null" /> when
    /// the guard refused or the dialog was cancelled.</returns>
    Task<AddToQueueResult?> AddAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Queues already classified input, without the guard or the dialog (for example items picked elsewhere).
    /// </summary>
    /// <returns>A short notice for the queue panel.</returns>
    Task<string> AddInputsAsync(IReadOnlyList<ClassifiedInput> inputs, CancellationToken cancellationToken = default);

    /// <summary>
    /// <see cref="AddInputsAsync" />, also returning the Workshop entries it put in the queue.
    /// </summary>
    Task<AddInputsResult> AddInputsWithEntriesAsync(
        IReadOnlyList<ClassifiedInput> inputs,
        CancellationToken cancellationToken = default);
}