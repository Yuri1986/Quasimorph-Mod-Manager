using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Models;
using QMM.Core.ModUpdates.Services;
using QMM.Tests.Common.Library.Services;

namespace QMM.Tests.Unit.ModUpdates.WhenComparingVersions;

public class ForGitHubMods
{
    private static readonly DateTimeOffset Published = new(2025, 3, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly LibraryFixture _fixture = new();
    private readonly ModVersionComparer _comparer = new();

    private InstalledMod Mod(string tag = "v1.0", DateTimeOffset? publishedAt = null, bool pinned = false) =>
        _fixture.Mod("QM_SortToTabs", "QM_SortToTabs", new GitHubModSource("NBKRedSpy", "QM_SortToTabs", "QM_SortToTabs.zip", tag, publishedAt ?? Published, false, pinned));

    private static RemoteModVersion Release(string tag, DateTimeOffset publishedAt) =>
        new(RemoteModVersionKind.Available, publishedAt, tag);

    [Test]
    public async Task ALaterReleaseWithAnotherTag_IsOutdated()
    {
        await Assert.That(_comparer.IsOutdated(Mod(), Release("v1.1", Published.AddDays(1)))).IsTrue();
    }

    [Test]
    public async Task ALaterReleaseWithTheSameTag_IsNotOutdated()
    {
        // A release edited or re-published under the same tag isn't a new version.
        await Assert.That(_comparer.IsOutdated(Mod(), Release("v1.0", Published.AddDays(1)))).IsFalse();
    }

    [Test]
    public async Task AnOlderReleaseWithAnotherTag_IsNotOutdated()
    {
        await Assert.That(_comparer.IsOutdated(Mod(), Release("v0.9", Published.AddDays(-1)))).IsFalse();
    }

    [Test]
    public async Task AnUnknownInstalledDate_ComparesTheTagOnly()
    {
        var mod = _fixture.Mod("QM_SortToTabs", "QM_SortToTabs", new GitHubModSource("NBKRedSpy", "QM_SortToTabs", "*.zip", "v1.0", null, false));

        await Assert.That(_comparer.IsOutdated(mod, Release("v1.1", Published))).IsTrue();
        await Assert.That(_comparer.IsOutdated(mod, Release("v1.0", Published))).IsFalse();
    }

    [Test]
    public async Task AcceptanceTestTwentyEight_APinnedMod_IsNeverOutdated()
    {
        await Assert.That(_comparer.IsOutdated(Mod(pinned: true), Release("v2.0", Published.AddYears(1)))).IsFalse();
    }

    [Test]
    public async Task AMissingRelease_IsNotOutdated()
    {
        await Assert.That(_comparer.IsOutdated(Mod(), RemoteModVersion.ReleaseMissing)).IsFalse();
    }

    [Test]
    public async Task IsNewerRelease_IgnoresPinning_SoTheQueueCanUseIt()
    {
        var pinned = new GitHubModSource("o", "r", "*.zip", "v1", Published, false, Pinned: true);

        await Assert.That(_comparer.IsNewerRelease(pinned, "v2", Published.AddDays(1))).IsTrue();
    }

    [Test]
    public async Task IsNewerRelease_WithAnUnknownInstalledDate_DependsOnlyOnTheTag()
    {
        var undated = new GitHubModSource("o", "r", "*.zip", "v1", null, false);

        await Assert.That(_comparer.IsNewerRelease(undated, "v2", Published)).IsTrue();
        await Assert.That(_comparer.IsNewerRelease(undated, "v1", Published)).IsFalse();
    }
}