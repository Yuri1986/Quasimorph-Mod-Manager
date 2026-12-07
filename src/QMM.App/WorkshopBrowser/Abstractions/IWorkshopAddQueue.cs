using QMM.Core.WorkshopBrowser.Models;

namespace QMM.App.WorkshopBrowser.Abstractions;

/// <summary>
/// The Workshop browser's Adds (the toolbar's "Add to queue" and the page's badges and banner), one at a time in the
/// order they came: the Add from Workshop guard, the queue (Steam's details and the app check), then the Required
/// items offer. Each browser keeps its own (register it as transient); call it on the UI thread.
/// </summary>
public interface IWorkshopAddQueue
{
    /// <summary>
    /// Raised on the UI thread when <see cref="IsBusy" /> changes.
    /// </summary>
    event EventHandler? IsBusyChanged;

    /// <summary>
    /// Whether an Add is running or waiting.
    /// </summary>
    bool IsBusy { get; }

    /// <summary>
    /// Adds Workshop item <paramref name="id" /> after the Adds before it.
    /// </summary>
    /// <param name="id">The item.</param>
    /// <param name="url">The page it was added from, queued as its input text, or <see langword="null" />.</param>
    /// <param name="required">The required items of the pages seen in the window it came from.</param>
    /// <param name="showNotice">Shows what the Add did, once it is done.</param>
    /// <returns>The Add; a failed one faults its task, and the next Add still runs.</returns>
    Task AddAsync(
        ulong id,
        Uri? url,
        IReadOnlyDictionary<ulong, IReadOnlyList<WorkshopRequiredItem>> required,
        Action<string?> showNotice);
}