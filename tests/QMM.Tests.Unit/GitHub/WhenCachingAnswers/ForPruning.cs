using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.AppData.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.GitHub.Services;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.Storage.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.GitHub.WhenCachingAnswers;

/// <summary>
/// <c>github-cache.json</c> drops answers unused for 30 days and keeps at most 200, the least recently used going first.
/// </summary>
public sealed class ForPruning : IDisposable
{
    private readonly FakeFileSystem _fileSystem = new();
    private readonly FakeClock _clock = new();
    private readonly IAppDataPaths _paths = Substitute.For<IAppDataPaths>();
    private readonly List<GitHubResponseCache> _caches = [];

    public ForPruning()
    {
        var root = _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "qmm-app-data");
        _paths.Root.Returns(root);
        _paths.GitHubCacheFile.Returns(_fileSystem.Path.Combine(root, "github-cache.json"));
    }

    private string CacheFile => _paths.GitHubCacheFile;

    [Test]
    public async Task AnEntryUnusedForTooLong_IsDroppedAtTheNextSave()
    {
        var cache = CreateCache();
        await cache.SetAsync("old", Entry("1"));
        _clock.Advance(GitHubResponseCache.MaxUnusedAge + TimeSpan.FromMinutes(1));

        await cache.SetAsync("new", Entry("2"));

        await Assert.That(await cache.GetAsync("old")).IsNull();
        await Assert.That(await CreateCache().GetAsync("old")).IsNull();
        await Assert.That(await CreateCache().GetAsync("new")).IsNotNull();
    }

    [Test]
    public async Task AnEntryReadRecently_IsKept()
    {
        var cache = CreateCache();
        await cache.SetAsync("used", Entry("1"));
        _clock.Advance(GitHubResponseCache.MaxUnusedAge - TimeSpan.FromDays(1));
        await cache.GetAsync("used");
        _clock.Advance(TimeSpan.FromDays(2));

        await cache.SetAsync("other", Entry("2"));

        await Assert.That(await CreateCache().GetAsync("used")).IsNotNull();
    }

    [Test]
    public async Task AnEntryOnlyReadInEarlierRuns_IsKept()
    {
        await CreateCache().SetAsync("used", Entry("1"));
        _clock.Advance(TimeSpan.FromDays(20));
        await CreateCache().GetAsync("used");
        _clock.Advance(TimeSpan.FromDays(20));

        await CreateCache().SetAsync("other", Entry("2"));

        await Assert.That(await CreateCache().GetAsync("used")).IsNotNull();
    }

    [Test]
    public async Task AReadSoonAfterTheLastSave_WritesNothing()
    {
        await CreateCache().SetAsync("used", Entry("1"));
        var saved = _fileSystem.File.ReadAllText(CacheFile);
        _clock.Advance(GitHubResponseCache.StampSaveInterval - TimeSpan.FromMinutes(1));

        await CreateCache().GetAsync("used");

        await Assert.That(_fileSystem.File.ReadAllText(CacheFile)).IsEqualTo(saved);
    }

    [Test]
    public async Task BeyondTheCap_TheLeastRecentlyUsedEntriesAreDropped()
    {
        var cache = CreateCache();
        for (var i = 0; i < GitHubResponseCache.MaxEntries + 5; i++)
        {
            await cache.SetAsync($"url{i}", Entry($"{i}"));
            _clock.Advance(TimeSpan.FromSeconds(1));
        }

        var reloaded = CreateCache();

        for (var i = 0; i < 5; i++)
        {
            await Assert.That(await reloaded.GetAsync($"url{i}")).IsNull();
        }

        await Assert.That(await reloaded.GetAsync("url5")).IsNotNull();
        await Assert.That(await reloaded.GetAsync($"url{GitHubResponseCache.MaxEntries + 4}")).IsNotNull();
    }

    [Test]
    public async Task AFileWithoutStamps_LoadsWithEveryEntryCountedAsUsedNow()
    {
        _fileSystem.Directory.CreateDirectory(_paths.Root);
        _fileSystem.File.WriteAllText(
            CacheFile,
            """{ "schemaVersion": 1, "entries": { "legacy": { "eTag": "\"e\"", "body": "{}" } } }""");
        var cache = CreateCache();

        var entry = await cache.GetAsync("legacy");
        _clock.Advance(GitHubResponseCache.MaxUnusedAge - TimeSpan.FromDays(1));
        await cache.SetAsync("other", Entry("2"));

        await Assert.That(entry).IsNotNull();
        await Assert.That(entry!.ETag).IsEqualTo("\"e\"");
        await Assert.That(await CreateCache().GetAsync("legacy")).IsNotNull();
    }

    [Test]
    public async Task TheFile_KeepsItsSchemaVersion_AndStoresTheStamp()
    {
        await CreateCache().SetAsync("url", Entry("1"));

        var json = _fileSystem.File.ReadAllText(CacheFile);

        await Assert.That(json).Contains("\"schemaVersion\": 1");
        await Assert.That(json).Contains("\"lastUsedUtc\"");
    }

    public void Dispose()
    {
        foreach (var cache in _caches)
        {
            cache.Dispose();
        }
    }

    private static GitHubCacheEntry Entry(string etag) => new($"\"{etag}\"", "{}");

    private GitHubResponseCache CreateCache()
    {
        var cache = new GitHubResponseCache(
            new JsonFileStore<GitHubCacheDocument>(_fileSystem, _clock, new AtomicFileWriter(_fileSystem), new FreePathFinder(_fileSystem), [], NullLogger<JsonFileStore<GitHubCacheDocument>>.Instance),
            _clock,
            _paths,
            NullLogger<GitHubResponseCache>.Instance);
        _caches.Add(cache);
        return cache;
    }
}