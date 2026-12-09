using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Services;
using QMM.Core.Queue.Models;
using QMM.Core.Queue.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Queue.WhenResolvingBadges;

public class ForGitHubEntries
{
    private static readonly DateTimeOffset Old = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset New = new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly LibraryFixture _fixture = new();
    private readonly QueueStatusResolver _resolver = new(new ModVersionComparer(), new QueueActivity());

    private static QueueEntry Entry(string tag, DateTimeOffset published) =>
        new(new GitHubModSource("o", "r", "Mod-*.zip", tag, published, false), "r", published, FakeClock.DefaultStart);

    private InstalledMod Installed(string owner, string repo, string tag, DateTimeOffset? published) =>
        _fixture.Mod("Mod", "Mod", new GitHubModSource(owner, repo, "Mod-*.zip", tag, published, false));

    [Test]
    public async Task ARepositoryNotInstalled_IsQueued()
    {
        await Assert.That(_resolver.Resolve(Entry("v2", New), [Installed("o", "other", "v1", Old)])).IsEqualTo(QueueEntryStatus.Queued);
    }

    [Test]
    public async Task TheSameRelease_IsInstalled_MatchingOwnerAndRepoIgnoringCase()
    {
        await Assert.That(_resolver.Resolve(Entry("v1", Old), [Installed("O", "R", "v1", Old)])).IsEqualTo(QueueEntryStatus.Installed);
    }

    [Test]
    public async Task ANewerReleaseWithAnotherTag_IsAnUpdate()
    {
        await Assert.That(_resolver.Resolve(Entry("v2", New), [Installed("o", "r", "v1", Old)])).IsEqualTo(QueueEntryStatus.UpdateAvailable);
    }

    [Test]
    public async Task ANewerDateWithTheSameTag_IsNoUpdate()
    {
        await Assert.That(_resolver.Resolve(Entry("v1", New), [Installed("o", "r", "v1", Old)])).IsEqualTo(QueueEntryStatus.Installed);
    }

    [Test]
    public async Task AnotherTagOverAnInstalledReleaseOfUnknownDate_IsAnUpdate()
    {
        await Assert.That(_resolver.Resolve(Entry("v2", New), [Installed("o", "r", "v1", null)])).IsEqualTo(QueueEntryStatus.UpdateAvailable);
    }

    [Test]
    public async Task AnOlderReleaseWithAnotherTag_IsNoUpdate()
    {
        await Assert.That(_resolver.Resolve(Entry("v0", Old), [Installed("o", "r", "v1", New)])).IsEqualTo(QueueEntryStatus.Installed);
    }
}