using System.Globalization;
using System.IO.Abstractions;
using System.Text.Json;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.DependencyInjection;
using QMM.Core.GitHub.Models;
using QMM.Core.GitHub.Services;
using QMM.Core.Http.Services;
using QMM.Tests.Common.Archives.Services;
using QMM.Tests.Common.GitHub.Services;

namespace QMM.Tests.Integration.GitHub.WhenCallingLiveGitHub;

/// <summary>
/// Reads the real release of the repository the maintainer picked for spec acceptance test 25, so the nightly run notices when
/// GitHub's answer or the repository's release files change shape.
/// </summary>
/// <remarks>
/// When <see cref="TokenVariable" /> is set (CI passes the built-in Actions token), the request is authenticated, so
/// the shared anonymous limit of a CI runner's IP (60 an hour) can't fail it. Without it the request is anonymous, as
/// QMM's own default is; the unit tests cover both paths. The token is never logged or put in a message.
/// </remarks>
[Category("Live")]
public class ForAcceptanceTestRepository
{
    /// <summary>
    /// The environment variable that holds an optional GitHub token for this test.
    /// </summary>
    public const string TokenVariable = "QMM_TEST_GITHUB_TOKEN";

    [Test]
    public async Task ItsLatestReleaseHasOneArchiveQmmCanInstall()
    {
        var services = new ServiceCollection();
        services.AddQmmCore();
        services.AddSingleton<IFileSystem, FileSystem>();
        await using var provider = services.BuildServiceProvider();
        var client = new GitHubReleaseClient(
            new HttpRequestTimeout(provider.GetRequiredService<IHttpClientFactory>(), TimeProvider.System),
            new InMemoryGitHubResponseCache(),
            new FakeGitHubTokenStore { Token = TokenFromEnvironment() },
            new GitHubApiOptions(),
            NullLogger<GitHubReleaseClient>.Instance);

        var lookup = await client.GetReleaseAsync("NBKRedSpy", "QM_SortToTabs", null, GitHubReleaseChannel.Stable);

        await Assert.That(lookup.IsSuccess).IsTrue().Because(Describe(lookup.Error));
        var selection = new GitHubAssetSelector(new ArchiveExtractorBuilder().Build()).Select(lookup.Release!, null);
        await Assert.That(selection).IsTypeOf<GitHubAssetSelected>();

        // The recorded fixture used by the offline tests names the same file.
        var fixture = JsonSerializer.Deserialize<GitHubRelease>(
            await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Fixtures", "GitHub", "NBKRedSpy_QM_SortToTabs_latest.json")))!;
        await Assert.That(((GitHubAssetSelected)selection).Asset.Name).IsEqualTo(fixture.Assets.Single().Name);
    }

    private static string? TokenFromEnvironment() =>
        Environment.GetEnvironmentVariable(TokenVariable) is { } token && !string.IsNullOrWhiteSpace(token)
            ? token.Trim()
            : null;

    private static string Describe(GitHubApiError? error)
    {
        var access = TokenFromEnvironment() is null ? "anonymous" : $"authenticated through {TokenVariable}";
        if (error is null)
        {
            return $"the lookup ({access}) failed without an error";
        }

        var reset = error.ResetAt is { } resetAt
            ? $", limit resets at {resetAt.UtcDateTime.ToString("u", CultureInfo.InvariantCulture)}"
            : string.Empty;
        return $"the lookup ({access}) failed: {error.Kind}: {error.Message}{reset}";
    }
}