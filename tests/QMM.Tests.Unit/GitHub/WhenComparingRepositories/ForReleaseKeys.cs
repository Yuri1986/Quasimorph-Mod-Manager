using QMM.Core.Library.Models;

namespace QMM.Tests.Unit.GitHub.WhenComparingRepositories;

public class ForReleaseKeys
{
    private static GitHubModSource Source(string owner, string repo, bool includePrerelease) =>
        new(owner, repo, "*.zip", "v1", null, includePrerelease);

    [Test]
    public async Task WithoutPreReleases_TheReleaseKeyIsTheKey()
    {
        var source = Source("Owner", "Pack", includePrerelease: false);

        await Assert.That(source.ReleaseKey).IsEqualTo("github:Owner/Pack");
    }

    [Test]
    public async Task WithPreReleases_TheReleaseKeyEndsInPrerelease()
    {
        await Assert.That(Source("Owner", "Pack", includePrerelease: true).ReleaseKey).IsEqualTo("github:Owner/Pack/prerelease");
    }

    [Test]
    public async Task TheSameRepositoryInAnotherCase_HasTheSameReleaseKey()
    {
        var first = Source("Owner", "Pack", includePrerelease: true);
        var second = Source("OWNER", "pack", includePrerelease: true);

        await Assert.That(GitHubModSource.KeyComparer.Equals(first.ReleaseKey, second.ReleaseKey)).IsTrue();
    }

    [Test]
    public async Task TheOtherChoiceAboutPreReleases_HasAnotherReleaseKey()
    {
        var first = Source("Owner", "Pack", includePrerelease: true);
        var second = Source("Owner", "Pack", includePrerelease: false);

        await Assert.That(GitHubModSource.KeyComparer.Equals(first.ReleaseKey, second.ReleaseKey)).IsFalse();
    }
}