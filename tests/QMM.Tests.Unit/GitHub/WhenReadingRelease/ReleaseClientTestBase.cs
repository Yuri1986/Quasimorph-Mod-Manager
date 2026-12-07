using System.Net;
using System.Text;

using Microsoft.Extensions.Logging.Testing;

using QMM.Core.GitHub.Models;
using QMM.Core.GitHub.Services;
using QMM.Core.Http.Services;
using QMM.Tests.Common.GitHub.Services;
using QMM.Tests.Common.Http.Services;

namespace QMM.Tests.Unit.GitHub.WhenReadingRelease;

/// <summary>
/// A <see cref="GitHubReleaseClient" /> on a scripted HTTP handler, an in-memory cache and a fake token.
/// </summary>
public abstract class ReleaseClientTestBase
{
    private readonly Queue<Func<HttpRequestMessage, HttpResponseMessage>> _answers = new();

    protected ReleaseClientTestBase()
    {
        Handler = new StubHttpMessageHandler(request => _answers.Count > 0
            ? _answers.Dequeue()(request)
            : new HttpResponseMessage(HttpStatusCode.InternalServerError));
        Client = new GitHubReleaseClient(
            new HttpRequestTimeout(new StubHttpClientFactory(Handler), TimeProvider.System),
            Cache,
            Token,
            new GitHubApiOptions(),
            Logger);
    }

    protected StubHttpMessageHandler Handler { get; }

    protected InMemoryGitHubResponseCache Cache { get; } = new();

    protected FakeGitHubTokenStore Token { get; } = new();

    protected FakeLogger<GitHubReleaseClient> Logger { get; } = new();

    protected GitHubReleaseClient Client { get; }

    [After(Test)]
    public void DisposeHandler() => Handler.Dispose();

    protected void Answer(Func<HttpRequestMessage, HttpResponseMessage> answer) => _answers.Enqueue(answer);

    protected void Answer(HttpStatusCode status, string body = "", string? etag = null, Action<HttpResponseMessage>? configure = null) =>
        Answer(_ =>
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