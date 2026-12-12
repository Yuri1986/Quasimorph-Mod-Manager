using System.Net;

using QMM.Core.GitHub.Models;
using QMM.Tests.Common.GitHub.Services;

namespace QMM.Tests.Unit.GitHub.WhenReadingRelease;

public class ForLatestRelease : ReleaseClientTestBase
{
    [Test]
    public async Task ItAsksForReleasesLatest_WithGitHubsHeaders()
    {
        Answer(HttpStatusCode.OK, new GitHubReleaseBuilder().Tag("v1.5.2").Assets("Mod-1.5.2.zip").ToJson());

        var lookup = await Client.GetReleaseAsync("NBKRedSpy", "QM_SortToTabs", null, GitHubReleaseChannel.Stable);

        await Assert.That(lookup.Release!.TagName).IsEqualTo("v1.5.2");
        await Assert.That(lookup.Release.Assets.Single().Name).IsEqualTo("Mod-1.5.2.zip");
        var request = Handler.Requests.Single();
        await Assert.That(request.RequestUri!.AbsoluteUri)
            .IsEqualTo("https://api.github.com/repos/NBKRedSpy/QM_SortToTabs/releases/latest");
        await Assert.That(request.Headers.Accept.ToString()).IsEqualTo("application/vnd.github+json");
        await Assert.That(request.Headers.GetValues("X-GitHub-Api-Version").Single()).IsEqualTo("2022-11-28");
        await Assert.That(request.Headers.Authorization).IsNull();
    }

    [Test]
    public async Task AStoredToken_IsSentAsBearer()
    {
        Token.Token = "secret-token";
        Answer(HttpStatusCode.OK, new GitHubReleaseBuilder().ToJson());

        _ = await Client.GetReleaseAsync("o", "r", null, GitHubReleaseChannel.Stable);

        var authorization = Handler.Requests.Single().Headers.Authorization!;
        await Assert.That(authorization.Scheme).IsEqualTo("Bearer");
        await Assert.That(authorization.Parameter).IsEqualTo("secret-token");
    }

    [Test]
    public async Task NotFound_SaysTheRepositoryHasNoPublishedRelease()
    {
        Answer(HttpStatusCode.NotFound, """{"message":"Not Found"}""");

        var lookup = await Client.GetReleaseAsync("o", "r", null, GitHubReleaseChannel.Stable);

        await Assert.That(lookup.Error!.Kind).IsEqualTo(GitHubApiErrorKind.NotFound);
        await Assert.That(lookup.Error.Message).IsEqualTo("o/r has no published release, or the repository doesn't exist.");
    }

    [Test]
    public async Task ARefusedToken_SaysToReplaceIt()
    {
        Token.Token = "bad";
        Answer(HttpStatusCode.Unauthorized);

        var lookup = await Client.GetReleaseAsync("o", "r", null, GitHubReleaseChannel.Stable);

        await Assert.That(lookup.Error!.Kind).IsEqualTo(GitHubApiErrorKind.Unauthorized);
        await Assert.That(lookup.Error.Message).Contains("Settings");
    }

    [Test]
    public async Task AnUnreadableAnswer_IsAnError_NotAnException()
    {
        Answer(HttpStatusCode.OK, "not json");

        var lookup = await Client.GetReleaseAsync("o", "r", null, GitHubReleaseChannel.Stable);

        await Assert.That(lookup.Error!.Kind).IsEqualTo(GitHubApiErrorKind.InvalidResponse);
    }

    [Test]
    public async Task ANetworkFailure_IsAnError_NotAnException()
    {
        Answer(_ => throw new HttpRequestException("No route to host"));

        var lookup = await Client.GetReleaseAsync("o", "r", null, GitHubReleaseChannel.Stable);

        await Assert.That(lookup.Error!.Kind).IsEqualTo(GitHubApiErrorKind.Network);
        await Assert.That(lookup.Error.Message).IsEqualTo("Couldn't reach GitHub: No route to host");
    }
}