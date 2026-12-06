using CommunityToolkit.Mvvm.ComponentModel;

using QMM.Core.ModUpdates.Models;

namespace QMM.App.ModUpdates.ViewModels;

/// <summary>
/// One mod being updated, as a tile of the download strip: "Update waiting", "Downloading update", "Installing", or the
/// error of a failed update.
/// </summary>
public sealed partial class UpdateTileViewModel : ObservableObject
{
    public UpdateTileViewModel(string key, bool isGitHub)
    {
        ArgumentNullException.ThrowIfNull(key);
        Key = key;
        IsGitHub = isGitHub;
    }

    /// <summary>
    /// The item's key within the run.
    /// </summary>
    public string Key { get; }

    /// <summary>
    /// Whether the item is a GitHub repository.
    /// </summary>
    public bool IsGitHub { get; }

    /// <summary>
    /// The automation ID of the tile.
    /// </summary>
    public string AutomationId => $"Queue.Update.{Key}";

    /// <summary>
    /// The title shown.
    /// </summary>
    [ObservableProperty]
    public partial string Title { get; set; } = string.Empty;

    /// <summary>
    /// The current stage.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText), nameof(IsFailed))]
    public partial ModUpdateItemStage Stage { get; set; }

    /// <summary>
    /// Why the update failed, for a failed tile.
    /// </summary>
    [ObservableProperty]
    public partial string? Error { get; set; }

    /// <summary>
    /// The stage as shown.
    /// </summary>
    public string StatusText => Stage switch
    {
        ModUpdateItemStage.Waiting => "Update waiting",
        ModUpdateItemStage.Downloading => "Downloading update",
        ModUpdateItemStage.Installing => "Installing",
        ModUpdateItemStage.Updated => "Updated",
        ModUpdateItemStage.Failed => "Failed",
        _ => "Cancelled",
    };

    /// <summary>
    /// Whether the update failed.
    /// </summary>
    public bool IsFailed => Stage == ModUpdateItemStage.Failed;
}