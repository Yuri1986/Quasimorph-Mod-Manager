using System.Net;

using QMM.Core.GitHub.Models;
using QMM.Tests.Common.GitHub.Services;

namespace QMM.Tests.Unit.GitHub.WhenReadingRelease;

public class ForCachedRelease : ReleaseClientTestBase
{
    private const string Url = "https://api.github.com/repos/o/r/releases/latest";

    [Test]
    public async Task AnAnswerWithAnETag_IsCached()
    {
        var json = new GitHubReleaseBuilder().Tag("v1").ToJson();
        Answer(HttpStatusCode.OK, json, "\"abc\"");

        _ = await Client.GetReleaseAsync("o", "r", null, GitHubReleaseChannel.Stable);

        await Assert.That(Cache.Entries[Url].ETag).IsEqualTo("\"abc\"");
        await Assert.That(Cache.Entries[Url].Body).IsEqualTo(json);
    }

    [Test]
    public async Task TheNextRequest_SendsIfNoneMatch_AndA304IsAnsweredFromTheCache()
    {
        Answer(HttpStatusCode.OK, new GitHubReleaseBuilder().Tag("v1").ToJson(), "\"abc\"");
        Answer(HttpStatusCode.NotModified);
        _ = await Client.GetReleaseAsync("o", "r", null, GitHubReleaseChannel.Stable);

        var lookup = await Client.GetReleaseAsync("o", "r", null, GitHubReleaseChannel.Stable);

        await Assert.That(lookup.Release!.TagName).IsEqualTo("v1");
        await Assert.That(Handler.Requests[1].Headers.GetValues("If-None-Match").Single()).IsEqualTo("\"abc\"");
    }

    [Test]
    public async Task ANewRelease_ReplacesTheCachedOne()
    {
        Answer(HttpStatusCode.OK, new GitHubReleaseBuilder().Tag("v1").ToJson(), "\"abc\"");
        Answer(HttpStatusCode.OK, new GitHubReleaseBuilder().Tag("v2").ToJson(), "\"def\"");
        _ = await Client.GetReleaseAsync("o", "r", null, GitHubReleaseChannel.Stable);

        var lookup = await Client.GetReleaseAsync("o", "r", null, GitHubReleaseChannel.Stable);

        await Assert.That(lookup.Release!.TagName).IsEqualTo("v2");
        await Assert.That(Cache.Entries[Url].ETag).IsEqualTo("\"def\"");
    }

    [Test]
    public async Task AnAnswerWithoutAnETag_IsntCached()
    {
        Answer(HttpStatusCode.OK, new GitHubReleaseBuilder().ToJson());

        _ = await Client.GetReleaseAsync("o", "r", null, GitHubReleaseChannel.Stable);

        await Assert.That(Cache.Entries).IsEmpty();
    }
}