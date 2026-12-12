using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.Installation.Models;
using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Models;
using QMM.Core.ModUpdates.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.ModUpdates.Services;

namespace QMM.Tests.Unit.ModUpdates.WhenUpdatingOneSourceKind;

public class ForGitHubUpdater
{
    private readonly LibraryFixture _fixture = new();
    private readonly IGitHubReleaseInstaller _installer = Substitute.For<IGitHubReleaseInstaller>();
    private readonly GitHubModUpdater _updater;
    private readonly RecordingItemProgress _items = new();
    private readonly ModUpdateRunState _run;

    public ForGitHubUpdater()
    {
        _updater = new GitHubModUpdater(_installer);
        _run = new ModUpdateRunState(_items, NullLogger.Instance);
    }

    private InstalledMod Mod(string folder, string repo, bool prerelease = false, bool pinned = false) =>
        _fixture.Mod(folder, folder, new GitHubModSource("owner", repo, "*.zip", "v1", null, prerelease, pinned));

    [Test]
    public async Task EachUnpinnedUpdateGroup_GetsOneTile_NamingItsMods()
    {
        InstalledMod[] mods =
        [
            Mod("ModA", "Pack"),
            Mod("ModB", "pack"),
            Mod("Early", "Pack", prerelease: true),
            Mod("Held", "Held", pinned: true),
            _fixture.Mod("1 Mod", "Mod1", new WorkshopModSource(1)),
        ];

        _updater.ReportWaiting(mods, _run);

        await Assert.That(_items.Reports.Select(report => (report.Key, report.Title)))
            .IsEquivalentTo([("github:owner/Pack", "ModA, ModB"), ("github:owner/Pack/prerelease", "Early")]);
    }

    [Test]
    public async Task AGroupThatFailedPartly_CountsItsUpdatedMods_AndStaysFailed()
    {
        _installer.UpdateAsync(Arg.Any<IReadOnlyList<InstalledMod>>(), Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>())
            .Returns(new GitHubInstallOutcome(InstallOutcomeStatus.Failed, ["ModA"], "ModB broke", [], "v2", ["ModA"]));

        await _updater.UpdateAsync([Mod("ModA", "Pack"), Mod("ModB", "Pack")], _run, null, CancellationToken.None);

        var result = _run.ToResult();
        await Assert.That(result.Updated).IsEquivalentTo(["ModA"]);
        await Assert.That(result.Failures).IsEquivalentTo([new InstallFailure("ModA, ModB", "ModB broke")]);
        await Assert.That(_items.StagesOf("github:owner/Pack")).IsEquivalentTo([ModUpdateItemStage.Downloading, ModUpdateItemStage.Failed]);
    }
}