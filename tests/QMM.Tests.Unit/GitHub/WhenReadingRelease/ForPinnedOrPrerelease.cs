using System.Net;
using System.Text.Json;
using QMM.Core.GitHub.Models;
using QMM.Tests.Common.GitHub.Services;

namespace QMM.Tests.Unit.GitHub.WhenReadingRelease;

public class ForPinnedOrPrerelease : ReleaseClientTestBase
{
    [Test]
    public async Task APinnedTag_IsReadByItsTag_WithSlashesKept()
    {
        Answer(HttpStatusCode.OK, new GitHubReleaseBuilder().Tag("release/1.2").ToJson());

        var lookup = await Client.GetReleaseAsync("o", "r", "release/1.2", false);

        await Assert.That(lookup.Release!.TagName).IsEqualTo("release/1.2");
        await Assert.That(Handler.Requests.Single().RequestUri!.AbsoluteUri)
            .IsEqualTo("https://api.github.com/repos/o/r/releases/tags/release/1.2");
    }

    [Test]
    public async Task AMissingTag_SaysSo()
    {
        Answer(HttpStatusCode.NotFound);

        var lookup = await Client.GetReleaseAsync("o", "r", "v9", false);

        await Assert.That(lookup.Error!.Message).IsEqualTo("o/r has no release tagged v9.");
    }

    [Test]
    public async Task ADraftTag_IsNeverReturned()
    {
        Answer(HttpStatusCode.OK, new GitHubReleaseBuilder().Tag("v2").Draft().ToJson());

        var lookup = await Client.GetReleaseAsync("o", "r", "v2", false);

        await Assert.That(lookup.Error!.Kind).IsEqualTo(GitHubApiErrorKind.NotFound);
    }

    [Test]
    public async Task WithPrereleases_TheNewestNonDraftOfTheList_IsTaken()
    {
        var releases = new[]
        {
            new GitHubReleaseBuilder().Tag("v3-draft").Draft().Build(),
            new GitHubReleaseBuilder().Tag("v2-beta").Prerelease().PublishedAt(new DateTimeOffset(2026, 5, 1, 0, 0, 0, TimeSpan.Zero)).Build(),
            new GitHubReleaseBuilder().Tag("v1").PublishedAt(new DateTimeOffset(2026, 4, 1, 0, 0, 0, TimeSpan.Zero)).Build(),
        };
        Answer(HttpStatusCode.OK, JsonSerializer.Serialize(releases));

        var lookup = await Client.GetReleaseAsync("o", "r", null, includePrerelease: true);

        await Assert.That(lookup.Release!.TagName).IsEqualTo("v2-beta");
        await Assert.That(Handler.Requests.Single().RequestUri!.AbsoluteUri)
            .IsEqualTo("https://api.github.com/repos/o/r/releases?per_page=20");
    }

    [Test]
    public async Task WithPrereleases_AnEmptyList_HasNoRelease()
    {
        Answer(HttpStatusCode.OK, "[]");

        var lookup = await Client.GetReleaseAsync("o", "r", null, includePrerelease: true);

        await Assert.That(lookup.Error!.Message).IsEqualTo("o/r has no published release.");
    }
}
