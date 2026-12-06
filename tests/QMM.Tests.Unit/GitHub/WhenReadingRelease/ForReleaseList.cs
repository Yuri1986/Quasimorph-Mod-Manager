using System.Net;
using System.Text.Json;

using QMM.Core.GitHub.Models;
using QMM.Tests.Common.GitHub.Services;

namespace QMM.Tests.Unit.GitHub.WhenReadingRelease;

public class ForReleaseList : ReleaseClientTestBase
{
    [Test]
    public async Task ThePublishedReleases_AreListedNewestFirst_WithoutDrafts()
    {
        var releases = new[]
        {
            new GitHubReleaseBuilder().Tag("v1.0.0").PublishedAt(new DateTimeOffset(2026, 4, 1, 0, 0, 0, TimeSpan.Zero)).Build(),
            new GitHubReleaseBuilder().Tag("v1.1.0-draft").Draft().Build(),
            new GitHubReleaseBuilder().Tag("v1.0.1-dev.2").Prerelease().PublishedAt(new DateTimeOffset(2026, 5, 1, 0, 0, 0, TimeSpan.Zero)).Build(),
        };
        Answer(HttpStatusCode.OK, JsonSerializer.Serialize(releases));

        var lookup = await Client.ListReleasesAsync("o", "r", 100);

        await Assert.That(lookup.Releases!.Select(release => release.TagName)).IsEquivalentTo(["v1.0.1-dev.2", "v1.0.0"]);
        await Assert.That(Handler.Requests.Single().RequestUri!.AbsoluteUri)
            .IsEqualTo("https://api.github.com/repos/o/r/releases?per_page=100");
    }

    [Test]
    public async Task NotFound_IsAnError()
    {
        Answer(HttpStatusCode.NotFound, """{"message":"Not Found"}""");

        var lookup = await Client.ListReleasesAsync("o", "r", 20);

        await Assert.That(lookup.IsSuccess).IsFalse();
        await Assert.That(lookup.Error!.Kind).IsEqualTo(GitHubApiErrorKind.NotFound);
    }
}