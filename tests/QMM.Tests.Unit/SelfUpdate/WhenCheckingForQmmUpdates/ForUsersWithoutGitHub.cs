using System.Net;
using System.Text;

using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.GitHub.Models;
using QMM.Core.GitHub.Services;
using QMM.Core.Http.Services;
using QMM.Core.Library.Services;
using QMM.Core.SelfUpdate.Services;
using QMM.Core.Settings.Models;
using QMM.Core.Versioning.Services;
using QMM.Core.Workshop.Services;
using QMM.Tests.Common.GitHub.Services;
using QMM.Tests.Common.Http.Services;
using QMM.Tests.Common.Shell.Services;
using QMM.Tests.Common.Versioning.Services;

namespace QMM.Tests.Unit.SelfUpdate.WhenCheckingForQmmUpdates;

/// <summary>
/// A manual copy whose user has no GitHub token (or no GitHub account): the check is anonymous, reuses the cached
/// answer, and a used-up anonymous limit is a failed check, never a crash.
/// </summary>
public class ForUsersWithoutGitHub
{
    private readonly Queue<Func<HttpResponseMessage>> _answers = new();
    private readonly StubHttpMessageHandler _handler;
    private readonly NotifyOnlySelfUpdateService _service;

    public ForUsersWithoutGitHub()
    {
        _handler = new StubHttpMessageHandler(_ => _answers.Count > 0
            ? _answers.Dequeue()()
            : new HttpResponseMessage(HttpStatusCode.InternalServerError));
        var client = new GitHubReleaseClient(
            new HttpRequestTimeout(new StubHttpClientFactory(_handler), TimeProvider.System),
            new InMemoryGitHubResponseCache(),
            new FakeGitHubTokenStore(),
            new GitHubApiOptions(),
            NullLogger<GitHubReleaseClient>.Instance);
        _service = new NotifyOnlySelfUpdateService(
            client,
            new FixedVersionProvider("0.1.0"),
            new SemanticVersionComparer(),
            new UpdateChannelPolicy(),
            new RecordingShellLauncher(),
            new ModPageLinks(new WorkshopAddresses(), new GitHubUrls()),
            NullLogger<NotifyOnlySelfUpdateService>.Instance);
    }

    [After(Test)]
    public void DisposeHandler() => _handler.Dispose();

    [Test]
    public async Task TheCheckIsAnonymous_AndStillFindsTheUpdate()
    {
        Answer(HttpStatusCode.OK, Release("v0.1.1"), "\"abc\"");

        var result = await _service.CheckAsync(QmmUpdateChannel.Stable);

        await Assert.That(result.Offer!.NewVersion).IsEqualTo("0.1.1");
        await Assert.That(_handler.Requests.Single().Headers.Authorization).IsNull();
    }

    [Test]
    public async Task TheNextStart_AsksWithTheCachedETag()
    {
        Answer(HttpStatusCode.OK, Release("v0.1.1"), "\"abc\"");
        Answer(HttpStatusCode.NotModified);
        _ = await _service.CheckAsync(QmmUpdateChannel.Stable);

        var result = await _service.CheckAsync(QmmUpdateChannel.Stable);

        await Assert.That(result.Offer!.NewVersion).IsEqualTo("0.1.1");
        await Assert.That(_handler.Requests[1].Headers.GetValues("If-None-Match").Single()).IsEqualTo("\"abc\"");
        await Assert.That(_handler.Requests[1].Headers.Authorization).IsNull();
    }

    [Test]
    public async Task AUsedUpAnonymousLimit_IsAFailedCheck()
    {
        Answer(HttpStatusCode.Forbidden, "{}", configure: response =>
        {
            response.Headers.Add("X-RateLimit-Remaining", "0");
            response.Headers.Add("X-RateLimit-Reset", "1767225600");
        });

        var result = await _service.CheckAsync(QmmUpdateChannel.Stable);

        await Assert.That(result.IsFailed).IsTrue();
        await Assert.That(result.Error).StartsWith("GitHub rate limit reached");
    }

    // The answer of the release listing, which every channel reads.
    private static string Release(string tag) =>
        "[" + new GitHubReleaseBuilder().Repository("Yuri1986/Quasimorph-Mod-Manager").Tag(tag).ToJson() + "]";

    private void Answer(HttpStatusCode status, string body = "", string? etag = null, Action<HttpResponseMessage>? configure = null) =>
        _answers.Enqueue(() =>
        {
            var response = new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
            if (etag is not null)
            {
                response.Headers.ETag = new System.Net.Http.Headers.EntityTagHeaderValue(etag);
            }

            configure?.Invoke(response);
            return response;
        });
}