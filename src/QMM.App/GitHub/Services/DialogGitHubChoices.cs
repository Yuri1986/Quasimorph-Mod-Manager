using QMM.App.Dialogs.Abstractions;
using QMM.App.GitHub.ViewModels;
using QMM.App.Import.Abstractions;
using QMM.Core.Archives.Models;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.Import.Models;

namespace QMM.App.GitHub.Services;

/// <summary>
/// <see cref="IGitHubChoices" /> with dialogs: <see cref="AssetPickerViewModel" /> for several archives, a confirmation
/// with the "needs building" warning for the source archive, and the archive import's mod picker for a mod pack.
/// </summary>
public sealed class DialogGitHubChoices : IGitHubChoices
{
    /// <summary>
    /// The title of the source-archive question.
    /// </summary>
    public const string ZipballTitle = "No release archive";

    /// <summary>
    /// The button that tries the source archive.
    /// </summary>
    public const string ZipballButton = "Try source code";

    /// <summary>
    /// The button that declines it.
    /// </summary>
    public const string CancelButton = "Cancel";

    private readonly IDialogService _dialogs;
    private readonly IModRootSelector _modSelector;

    public DialogGitHubChoices(IDialogService dialogs, IModRootSelector modSelector)
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(modSelector);
        _dialogs = dialogs;
        _modSelector = modSelector;
    }

    /// <inheritdoc />
    public Task<GitHubReleaseAsset?> ChooseAssetAsync(string repository, GitHubRelease release, IReadOnlyList<GitHubReleaseAsset> candidates) =>
        _dialogs.ShowDialogAsync(new AssetPickerViewModel(repository, release, candidates));

    /// <inheritdoc />
    public Task<bool> ConfirmZipballAsync(string repository, GitHubRelease release)
    {
        ArgumentNullException.ThrowIfNull(release);
        var message =
            $"Release {release.TagName} of {repository} has no {ArchiveFormats.ExtensionsText} file. QMM can try the repository's "
            + "source code archive instead, but most mod repositories hold source code that needs building, so this "
            + "only works when the repository contains a built mod (a modmanifest.json next to the DLLs).";
        return _dialogs.ConfirmAsync(ZipballTitle, message, ZipballButton, CancelButton);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<FoundModRoot>> SelectModsAsync(ImportPackage package) => _modSelector.SelectAsync(package);
}