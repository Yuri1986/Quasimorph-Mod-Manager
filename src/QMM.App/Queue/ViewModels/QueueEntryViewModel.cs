using System.Globalization;

using CommunityToolkit.Mvvm.Input;

using QMM.Core.Queue.Models;

namespace QMM.App.Queue.ViewModels;

/// <summary>
/// One row of the download queue panel: title, ID and status badge, with the panel's Remove and Open page commands.
/// </summary>
public sealed class QueueEntryViewModel
{
    public QueueEntryViewModel(
        QueueEntry entry,
        QueueEntryStatus status,
        IAsyncRelayCommand<QueueEntryViewModel> removeCommand,
        IRelayCommand<QueueEntryViewModel> openPageCommand)
    {
        ArgumentNullException.ThrowIfNull(entry);
        Entry = entry;
        Status = status;
        RemoveCommand = removeCommand;
        OpenPageCommand = openPageCommand;
    }

    /// <summary>
    /// The queue entry.
    /// </summary>
    public QueueEntry Entry { get; }

    /// <summary>
    /// The entry's badge.
    /// </summary>
    public QueueEntryStatus Status { get; }

    /// <summary>
    /// The title, or "Workshop item &lt;id&gt;" when Steam gave none.
    /// </summary>
    public string Title => Entry.DisplayTitle;

    /// <summary>
    /// The Workshop ID as text.
    /// </summary>
    public string IdText => Entry.WorkshopId?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;

    /// <summary>
    /// The badge's text.
    /// </summary>
    public string StatusText => Status switch
    {
        QueueEntryStatus.Installed => "Installed",
        QueueEntryStatus.UpdateAvailable => "Update available",
        QueueEntryStatus.Failed => "Failed",
        _ => "Queued",
    };

    /// <summary>
    /// Whether the last download or install failed.
    /// </summary>
    public bool IsFailed => Status == QueueEntryStatus.Failed;

    /// <summary>
    /// The error of a failed entry, shown as its tooltip and under its title.
    /// </summary>
    public string? Error => Entry.Error;

    /// <summary>
    /// The row's automation ID: <c>Queue.Entry.&lt;id&gt;</c>.
    /// </summary>
    public string AutomationId => $"Queue.Entry.{IdText}";

    /// <summary>
    /// Removes the entry from the queue.
    /// </summary>
    public IAsyncRelayCommand<QueueEntryViewModel> RemoveCommand { get; }

    /// <summary>
    /// Opens the item's page in the Workshop browser.
    /// </summary>
    public IRelayCommand<QueueEntryViewModel> OpenPageCommand { get; }
}