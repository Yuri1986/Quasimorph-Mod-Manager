using System.Globalization;

using CommunityToolkit.Mvvm.Input;

using QMM.Core.Library.Models;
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
        IAsyncRelayCommand<QueueEntryViewModel> openPageCommand)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(removeCommand);
        ArgumentNullException.ThrowIfNull(openPageCommand);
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
    /// The item's identity: the Workshop ID, or <c>owner/repo</c> with the tag and the release file for GitHub.
    /// </summary>
    public string IdText => Entry.Source switch
    {
        GitHubModSource gitHub => string.Join(
            " · ",
            new[] { gitHub.FullName, gitHub.Pinned ? $"{gitHub.Tag} (pinned)" : gitHub.Tag, Entry.AssetName }
                .Where(part => !string.IsNullOrEmpty(part))),
        _ => Entry.WorkshopId?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
    };

    /// <summary>
    /// Whether the entry is a GitHub repository (shown with the GitHub icon).
    /// </summary>
    public bool IsGitHub => Entry.Source is GitHubModSource;

    /// <summary>
    /// The badge's text.
    /// </summary>
    public string StatusText => Status switch
    {
        QueueEntryStatus.Installed => "Installed",
        QueueEntryStatus.UpdateAvailable => "Update available",
        QueueEntryStatus.Pinned => "Pinned",
        QueueEntryStatus.Failed => "Failed",
        QueueEntryStatus.Waiting => "Waiting",
        QueueEntryStatus.Downloading => "Downloading",
        _ => "Queued",
    };

    /// <summary>
    /// Whether the running download is downloading or installing the entry (the tile shows a busy bar).
    /// </summary>
    public bool IsDownloading => Status == QueueEntryStatus.Downloading;

    /// <summary>
    /// Whether the last download or install failed.
    /// </summary>
    public bool IsFailed => Status == QueueEntryStatus.Failed;

    /// <summary>
    /// The error of a failed entry, shown as its tooltip and under its title.
    /// </summary>
    public string? Error => Entry.Error;

    /// <summary>
    /// The row's automation ID: <c>Queue.Entry.&lt;id&gt;</c>, or <c>Queue.Entry.&lt;owner&gt;/&lt;repo&gt;</c>.
    /// </summary>
    public string AutomationId => Entry.Source is GitHubModSource gitHub
        ? $"Queue.Entry.{gitHub.FullName}"
        : $"Queue.Entry.{IdText}";

    /// <summary>
    /// Removes the entry from the queue.
    /// </summary>
    public IAsyncRelayCommand<QueueEntryViewModel> RemoveCommand { get; }

    /// <summary>
    /// Opens the item's page in the Workshop browser.
    /// </summary>
    public IAsyncRelayCommand<QueueEntryViewModel> OpenPageCommand { get; }
}