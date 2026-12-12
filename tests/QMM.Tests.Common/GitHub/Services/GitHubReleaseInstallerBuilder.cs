using System.IO.Abstractions;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.AppData.Abstractions;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Services;
using QMM.Core.Import.Abstractions;
using QMM.Core.Installation.Abstractions;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Archives.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Common.GitHub.Services;

/// <summary>
/// Builds the real <see cref="GitHubReleaseInstaller" /> with its real package fetcher, target chooser, asset selector
/// and install planner around the test doubles a test gives it. The temp folder is the app-data location unless one
/// is given.
/// </summary>
public sealed class GitHubReleaseInstallerBuilder
{
    public required IGitHubReleaseClient Client { get; init; }

    public required IGitHubDownloader Downloader { get; init; }

    public required IStagingArea Staging { get; init; }

    public required IImportPreparer Preparer { get; init; }

    public required IModInstaller Installer { get; init; }

    /// <summary>
    /// The answers to the asset, source-archive and mod questions; asked by the installer and the target chooser.
    /// </summary>
    public IGitHubChoices Choices { get; init; } = new ScriptedGitHubChoices();

    public IFileSystem FileSystem { get; init; } = new FakeFileSystem();

    public IAppDataLocation? Location { get; init; }

    public ILogger<GitHubReleaseInstaller> Logger { get; init; } = NullLogger<GitHubReleaseInstaller>.Instance;

    public GitHubReleaseInstaller Build()
    {
        var location = Location ?? new FixedAppDataLocation(Path.GetTempPath());
        return new GitHubReleaseInstaller(
            Client,
            Choices,
            new GitHubReleasePackageFetcher(
                new GitHubTargetChooser(new GitHubAssetSelector(new ArchiveExtractorBuilder().Build()), Choices),
                Downloader,
                new GitHubDownloadProgressFactory(),
                Staging,
                Preparer,
                FileSystem,
                NullLogger<GitHubReleasePackageFetcher>.Instance),
            new GitHubInstallPlanner(location),
            Installer,
            location,
            Logger);
    }
}