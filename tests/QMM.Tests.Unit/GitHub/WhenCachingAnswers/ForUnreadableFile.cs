using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using QMM.Core.AppData.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.GitHub.Services;
using QMM.Core.Storage.Abstractions;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.GitHub.WhenCachingAnswers;

/// <summary>
/// <c>github-cache.json</c> can't be read (locked, no access): the cache works empty for this run and never saves over
/// the file it couldn't read.
/// </summary>
public sealed class ForUnreadableFile : IDisposable
{
    private readonly IJsonFileStore<GitHubCacheDocument> _store = Substitute.For<IJsonFileStore<GitHubCacheDocument>>();
    private readonly IAppDataPaths _paths = Substitute.For<IAppDataPaths>();
    private readonly GitHubResponseCache _cache;

    public ForUnreadableFile()
    {
        var root = Path.Combine(Path.GetTempPath(), "qmm-app-data");
        _paths.Root.Returns(root);
        _paths.GitHubCacheFile.Returns(Path.Combine(root, "github-cache.json"));
        _cache = new GitHubResponseCache(_store, new FakeClock(), _paths, NullLogger<GitHubResponseCache>.Instance);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ANewAnswer_IsKeptInMemory_ButNotSaved(bool deniedAccess)
    {
        Exception failure = deniedAccess ? new UnauthorizedAccessException("Access denied.") : new IOException("The file is locked.");
        _store.LoadAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).ThrowsAsync(failure);

        await _cache.SetAsync("url", new GitHubCacheEntry("\"e\"", "{}"));

        await Assert.That(await _cache.GetAsync("url")).IsNotNull();
        await _store.DidNotReceiveWithAnyArgs().SaveAsync(default!, default!, default);
    }

    public void Dispose() => _cache.Dispose();
}