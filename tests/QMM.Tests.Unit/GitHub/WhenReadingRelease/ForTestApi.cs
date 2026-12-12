using System.Net;
using System.Text;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using QMM.Core.GitHub.Models;
using QMM.Core.GitHub.Services;
using QMM.Core.Http.Services;
using QMM.Tests.Common.GitHub.Services;
using QMM.Tests.Common.Http.Services;

namespace QMM.Tests.Unit.GitHub.WhenReadingRelease;

public sealed class ForTestApi : IDisposable
{
    private readonly StubHttpMessageHandler _handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK)
    {
        Content = new StringContent(new GitHubReleaseBuilder().ToJson(), Encoding.UTF8, "application/json"),
    });

    private readonly FakeLogger<GitHubReleaseClient> _logger = new();

    public void Dispose() => _handler.Dispose();

    private GitHubReleaseClient CreateClient(Uri baseAddress) => new(
        new HttpRequestTimeout(new StubHttpClientFactory(_handler), TimeProvider.System),
        new InMemoryGitHubResponseCache(),
        new FakeGitHubTokenStore(),
        new GitHubApiOptions { BaseAddress = baseAddress },
        _logger);

    [Test]
    public async Task ItAsksTheTestApi_AndWarnsOnce()
    {
        var client = CreateClient(new Uri("http://127.0.0.1:5123/"));

        _ = await client.GetReleaseAsync("o", "r", null, GitHubReleaseChannel.Stable);
        _ = await client.GetReleaseAsync("o", "other", null, GitHubReleaseChannel.Stable);

        await Assert.That(_handler.Requests[0].RequestUri!.AbsoluteUri).IsEqualTo("http://127.0.0.1:5123/repos/o/r/releases/latest");
        var warnings = _logger.Collector.GetSnapshot().Where(record => record.Level == LogLevel.Warning).ToList();
        await Assert.That(warnings).Count().IsEqualTo(1);
        await Assert.That(warnings[0].Message).Contains("--github-api");
    }

    [Test]
    public async Task GitHubsOwnAddress_IsNotAWarning()
    {
        var client = CreateClient(GitHubApiOptions.GitHubBaseAddress);

        _ = await client.GetReleaseAsync("o", "r", null, GitHubReleaseChannel.Stable);

        await Assert.That(_logger.Collector.GetSnapshot().Any(record => record.Level == LogLevel.Warning)).IsFalse();
    }
}