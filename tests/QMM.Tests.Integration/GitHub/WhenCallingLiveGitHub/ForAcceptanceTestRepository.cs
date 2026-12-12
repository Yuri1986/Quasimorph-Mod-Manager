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
/// Reads the real release of the repository Jerzy picked for spec acceptance test 25, so the nightly run notices when
/// GitHub's answer or the repository's release files change shape.
/// </summary>
[Category("Live")]
public class ForAcceptanceTestRepository
{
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
            new FakeGitHubTokenStore(),
            new GitHubApiOptions(),
            NullLogger<GitHubReleaseClient>.Instance);

        var lookup = await client.GetReleaseAsync("NBKRedSpy", "QM_SortToTabs", null, GitHubReleaseChannel.Stable);

        await Assert.That(lookup.IsSuccess).IsTrue();
        var selection = new GitHubAssetSelector(new ArchiveExtractorBuilder().Build()).Select(lookup.Release!, null);
        await Assert.That(selection).IsTypeOf<GitHubAssetSelected>();

        // The recorded fixture used by the offline tests names the same file.
        var fixture = JsonSerializer.Deserialize<GitHubRelease>(
            await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Fixtures", "GitHub", "NBKRedSpy_QM_SortToTabs_latest.json")))!;
        await Assert.That(((GitHubAssetSelected)selection).Asset.Name).IsEqualTo(fixture.Assets.Single().Name);
    }
}