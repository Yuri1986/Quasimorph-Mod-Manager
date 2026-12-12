using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.GitHub.Services;
using QMM.Core.Library.Services;
using QMM.Core.SelfUpdate.Services;
using QMM.Core.Settings.Models;
using QMM.Core.Versioning.Services;
using QMM.Core.Workshop.Services;
using QMM.Tests.Common.GitHub.Services;
using QMM.Tests.Common.Shell.Services;
using QMM.Tests.Common.Versioning.Services;

namespace QMM.Tests.Unit.SelfUpdate;

/// <summary>
/// The notify-only service for a running 0.1.0 (or another version, through <see cref="CreateService" />), over a
/// substitute release client and a recording shell.
/// </summary>
public abstract class NotifyOnlyTestBase
{
    protected const string Running = "0.1.0";

    protected NotifyOnlyTestBase()
    {
        Service = CreateService(Running);
    }

    protected IGitHubReleaseClient Releases { get; } = Substitute.For<IGitHubReleaseClient>();

    protected RecordingShellLauncher Shell { get; } = new();

    protected NotifyOnlySelfUpdateService Service { get; }

    /// <summary>
    /// A service over the same release client and shell for a copy that runs <paramref name="running" />.
    /// </summary>
    protected NotifyOnlySelfUpdateService CreateService(string running) =>
        new(
            Releases,
            new FixedVersionProvider(running),
            new SemanticVersionComparer(),
            new UpdateChannelPolicy(),
            Shell,
            new ModPageLinks(new WorkshopAddresses(), new GitHubUrls()),
            NullLogger<NotifyOnlySelfUpdateService>.Instance);

    protected void Newest(GitHubRelease release) => Listed(release);

    protected void Listed(params GitHubRelease[] releases) =>
        Releases.ListReleasesAsync("Yuri1986", "Quasimorph-Mod-Manager", 100, Arg.Any<CancellationToken>())
            .Returns(GitHubReleaseListLookup.Found(releases));

    protected static GitHubRelease Release(string tag, string? notes = "Fixes.") =>
        new GitHubReleaseBuilder().Repository("Yuri1986/Quasimorph-Mod-Manager").Tag(tag).Build() with { Body = notes };
}