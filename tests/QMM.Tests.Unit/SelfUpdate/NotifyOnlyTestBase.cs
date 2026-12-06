using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.SelfUpdate.Services;
using QMM.Core.Settings.Models;
using QMM.Core.Versioning.Services;
using QMM.Tests.Common.GitHub.Services;
using QMM.Tests.Common.Shell.Services;
using QMM.Tests.Common.Versioning.Services;

namespace QMM.Tests.Unit.SelfUpdate;

/// <summary>
/// The notify-only service for a running 0.1.0, over a substitute release client and a recording shell.
/// </summary>
public abstract class NotifyOnlyTestBase
{
    protected const string Running = "0.1.0";

    protected NotifyOnlyTestBase()
    {
        Service = new NotifyOnlySelfUpdateService(
            Releases,
            new FixedVersionProvider(Running),
            new SemanticVersionComparer(),
            new UpdateChannelPolicy(new SemanticVersionComparer()),
            Shell,
            NullLogger<NotifyOnlySelfUpdateService>.Instance);
    }

    protected IGitHubReleaseClient Releases { get; } = Substitute.For<IGitHubReleaseClient>();

    protected RecordingShellLauncher Shell { get; } = new();

    protected NotifyOnlySelfUpdateService Service { get; }

    protected void Newest(GitHubRelease release) =>
        Releases.GetReleaseAsync("Yuri1986", "Quasimorph-Mod-Manager", null, Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(GitHubReleaseLookup.Found(release));

    protected void Listed(params GitHubRelease[] releases) =>
        Releases.ListReleasesAsync("Yuri1986", "Quasimorph-Mod-Manager", 100, Arg.Any<CancellationToken>())
            .Returns(GitHubReleaseListLookup.Found(releases));

    protected static GitHubRelease Release(string tag, string? notes = "Fixes.") =>
        new GitHubReleaseBuilder().Repository("Yuri1986/Quasimorph-Mod-Manager").Tag(tag).Build() with { Body = notes };
}