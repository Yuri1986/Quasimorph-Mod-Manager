using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using QMM.App.Dialogs.ViewModels;
using QMM.Core.GitHub.Models;

namespace QMM.App.GitHub.ViewModels;

/// <summary>
/// The dialog that asks which of a release's archives to install. Its result is the chosen file; closing it or
/// "Cancel" gives none. The choice is remembered as a pattern, so updates don't ask again.
/// </summary>
public sealed partial class AssetPickerViewModel : DialogViewModel<GitHubReleaseAsset>
{
    /// <summary>
    /// Creates the dialog for <paramref name="candidates" /> of <paramref name="release" />.
    /// </summary>
    public AssetPickerViewModel(string repository, GitHubRelease release, IReadOnlyList<GitHubReleaseAsset> candidates)
    {
        ArgumentNullException.ThrowIfNull(release);
        ArgumentNullException.ThrowIfNull(candidates);
        Message =
            $"Release {release.TagName} of {repository} has {candidates.Count} archives. Choose the one to install; "
            + "QMM remembers the choice for updates.";
        Assets = candidates;
        ChooseCommand = new RelayCommand(() => Close(SelectedAsset), () => SelectedAsset is not null);
        CancelCommand = new RelayCommand(() => Close(null));
    }

    /// <inheritdoc />
    public override string Title => "Choose the file to install";

    /// <summary>
    /// What the dialog asks.
    /// </summary>
    public string Message { get; }

    /// <summary>
    /// The archives, in the release's order.
    /// </summary>
    public IReadOnlyList<GitHubReleaseAsset> Assets { get; }

    /// <summary>
    /// The archive picked in the list.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ChooseCommand))]
    public partial GitHubReleaseAsset? SelectedAsset { get; set; }

    /// <summary>
    /// Closes the dialog with <see cref="SelectedAsset" />; available once one is picked.
    /// </summary>
    public IRelayCommand ChooseCommand { get; }

    /// <summary>
    /// Chooses nothing.
    /// </summary>
    public IRelayCommand CancelCommand { get; }
}
