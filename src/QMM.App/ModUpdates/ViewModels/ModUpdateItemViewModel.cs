using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using QMM.App.Library.Abstractions;
using QMM.Core.ModUpdates.Models;

namespace QMM.App.ModUpdates.ViewModels;

/// <summary>
/// One row of the update dialog: an outdated mod with its checkbox (ticked by default), its source, the installed and
/// the new version's dates, and its change notes link.
/// </summary>
public sealed partial class ModUpdateItemViewModel : ObservableObject
{
    /// <summary>
    /// The text shown for a date that isn't known.
    /// </summary>
    public const string UnknownTime = "unknown";

    /// <summary>
    /// Creates the row for <paramref name="update" />.
    /// </summary>
    /// <param name="update">The outdated mod.</param>
    /// <param name="source">The source as the library shows it, for example "Workshop 3348894966".</param>
    /// <param name="formatter">Formats the dates in local time.</param>
    /// <param name="index">The row's position, for its automation ID.</param>
    /// <param name="openChangeNotes">Opens the change notes page.</param>
    public ModUpdateItemViewModel(
        ModUpdateCandidate update,
        string source,
        IModDisplayFormatter formatter,
        int index,
        Func<Uri, Task> openChangeNotes)
    {
        ArgumentNullException.ThrowIfNull(update);
        ArgumentNullException.ThrowIfNull(formatter);
        ArgumentNullException.ThrowIfNull(openChangeNotes);
        Update = update;
        Source = update.Remote.Tag is { } tag ? $"{source} ({tag})" : source;
        InstalledText = update.InstalledAt is { } installedAt ? formatter.FormatLocalTime(installedAt) : UnknownTime;
        UpdatedText = update.Remote.UpdatedAt is { } updatedAt ? formatter.FormatLocalTime(updatedAt) : UnknownTime;
        AutomationId = string.Create(CultureInfo.InvariantCulture, $"ModUpdates.Item{index + 1}");
        OpenChangeNotesCommand = new AsyncRelayCommand(
            () => update.Remote.ChangeNotesUrl is { } url ? openChangeNotes(url) : Task.CompletedTask,
            () => update.Remote.ChangeNotesUrl is not null);
    }

    /// <summary>
    /// The outdated mod.
    /// </summary>
    public ModUpdateCandidate Update { get; }

    /// <summary>
    /// The mod's title.
    /// </summary>
    public string Title => Update.Title;

    /// <summary>
    /// The source, with the new release's tag for a GitHub mod.
    /// </summary>
    public string Source { get; }

    /// <summary>
    /// When the installed version was installed (local time), or "unknown".
    /// </summary>
    public string InstalledText { get; }

    /// <summary>
    /// When the new version was published (local time), or "unknown".
    /// </summary>
    public string UpdatedText { get; }

    /// <summary>
    /// The row's checkbox automation ID, <c>ModUpdates.Item&lt;n&gt;</c>.
    /// </summary>
    public string AutomationId { get; }

    /// <summary>
    /// The change notes link's automation ID.
    /// </summary>
    public string ChangeNotesAutomationId => $"{AutomationId}.ChangeNotes";

    /// <summary>
    /// Whether the mod will be updated by "Update selected".
    /// </summary>
    [ObservableProperty]
    public partial bool IsSelected { get; set; } = true;

    /// <summary>
    /// Opens the Workshop change notes or the GitHub release page in the system browser.
    /// </summary>
    public IAsyncRelayCommand OpenChangeNotesCommand { get; }
}