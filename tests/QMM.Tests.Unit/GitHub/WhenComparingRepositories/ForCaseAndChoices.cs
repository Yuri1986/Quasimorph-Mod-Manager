using QMM.Core.Library.Models;
using QMM.Core.Queue.Models;

namespace QMM.Tests.Unit.GitHub.WhenComparingRepositories;

public class ForCaseAndChoices
{
    private static GitHubModSource Source(string owner, string repo, string tag = "v1", bool includePrerelease = false) =>
        new(owner, repo, "*.zip", tag, null, includePrerelease);

    [Test]
    public async Task OwnerAndRepositoryInAnotherCase_AreTheSameRepository()
    {
        var first = Source("SomeOwner", "Some-Repo");
        var second = Source("someowner", "SOME-REPO");

        await Assert.That(first.IsSameRepository(second)).IsTrue();
        await Assert.That(second.IsSameRepository(first)).IsTrue();
        await Assert.That(first.RepositoryKey).IsEqualTo(second.RepositoryKey);
    }

    [Test]
    public async Task TagAndReleaseChoice_DontMatter()
    {
        await Assert.That(Source("Owner", "Repo", "v1").IsSameRepository(Source("Owner", "Repo", "v2", includePrerelease: true))).IsTrue();
    }

    [Test]
    [Arguments("Other", "Repo")]
    [Arguments("Owner", "Other")]
    public async Task AnotherOwnerOrRepository_IsAnotherRepository(string owner, string repo)
    {
        await Assert.That(Source("Owner", "Repo").IsSameRepository(Source(owner, repo))).IsFalse();
    }

    [Test]
    public async Task TheQueueKey_IsTheRepositoryKey()
    {
        var source = Source("SomeOwner", "Some-Repo");

        var entry = new QueueEntry(source, string.Empty, null, DateTimeOffset.UnixEpoch);

        await Assert.That(entry.Key).IsEqualTo(source.RepositoryKey);
    }
}