using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.App.SelfUpdate.Abstractions;
using QMM.App.SelfUpdate.Models;
using QMM.App.SelfUpdate.Services;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.GitHub.Services;
using QMM.Core.Library.Services;
using QMM.Core.Settings.Models;
using QMM.Core.Workshop.Services;
using QMM.Tests.Common.Versioning.Services;

using Velopack;

namespace QMM.Tests.Unit.SelfUpdate;

/// <summary>
/// The Velopack service for a running 0.1.0, over a substitute update manager.
/// </summary>
public abstract class VelopackTestBase
{
    protected const string Running = "0.1.0";

    protected VelopackTestBase()
    {
        Manager.IsInstalled.Returns(true);
        Releases.GetReleaseAsync(default!, default!, default, default, default)
            .ReturnsForAnyArgs(GitHubReleaseLookup.Failed(new GitHubApiError(GitHubApiErrorKind.NotFound, "No release.")));
        Service = new VelopackSelfUpdateService(Manager, Releases, new FixedVersionProvider(Running), new ModPageLinks(new WorkshopAddresses(), new GitHubUrls()), NullLogger<VelopackSelfUpdateService>.Instance);
    }

    protected IVelopackUpdateManager Manager { get; } = Substitute.For<IVelopackUpdateManager>();

    protected IGitHubReleaseClient Releases { get; } = Substitute.For<IGitHubReleaseClient>();

    protected VelopackSelfUpdateService Service { get; }

    protected static UpdateInfo Update(string version, bool downgrade = false, string? notes = "Fixes.") =>
        new(
            new VelopackAsset
            {
                PackageId = "QuasimorphModManager",
                Version = SemanticVersion.Parse(version),
                Type = VelopackAssetType.Full,
                FileName = $"QuasimorphModManager-{version}-win-x64-full.nupkg",
                NotesMarkdown = notes!,
            },
            downgrade,
            null!,
            []);

    protected void Offers(UpdateInfo? update) =>
        Manager.CheckForUpdatesAsync(Arg.Any<QmmUpdateChannel>()).Returns(Task.FromResult(VelopackUpdateCheck.Of(update)));

    protected void ChannelIsEmpty() =>
        Manager.CheckForUpdatesAsync(Arg.Any<QmmUpdateChannel>()).Returns(Task.FromResult(VelopackUpdateCheck.ChannelEmpty));
}