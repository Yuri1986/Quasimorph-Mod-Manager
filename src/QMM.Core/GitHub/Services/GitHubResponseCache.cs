using Microsoft.Extensions.Logging;

using QMM.Core.AppData.Abstractions;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.Storage.Abstractions;
using QMM.Core.Storage.Exceptions;

namespace QMM.Core.GitHub.Services;

/// <summary>
/// <see cref="IGitHubResponseCache" /> in <c>&lt;AppData&gt;/github-cache.json</c>, read once and saved after each
/// change. A corrupt file is moved aside by the store and a file written by a newer QMM is left alone; either way the
/// cache starts empty, and in the second case isn't saved during this run.
/// </summary>
public sealed class GitHubResponseCache : IGitHubResponseCache, IDisposable
{
    /// <summary>
    /// The cache's file name in <c>&lt;AppData&gt;</c>.
    /// </summary>
    public const string FileName = "github-cache.json";

    private readonly IJsonFileStore<GitHubCacheDocument> _store;
    private readonly ILogger<GitHubResponseCache> _logger;
    private readonly string _path;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private Dictionary<string, GitHubCacheEntry>? _entries;
    private bool _readOnly;

    public GitHubResponseCache(IJsonFileStore<GitHubCacheDocument> store, IAppDataPaths paths, ILogger<GitHubResponseCache> logger)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(logger);
        _store = store;
        _logger = logger;
        _path = Path.Combine(paths.Root, FileName);
    }

    /// <inheritdoc />
    public async Task<GitHubCacheEntry?> GetAsync(string url, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(url);
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return (await LoadAsync(cancellationToken).ConfigureAwait(false)).GetValueOrDefault(url);
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <inheritdoc />
    public async Task SetAsync(string url, GitHubCacheEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(url);
        ArgumentNullException.ThrowIfNull(entry);
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var entries = await LoadAsync(cancellationToken).ConfigureAwait(false);
            entries[url] = entry;
            if (_readOnly)
            {
                return;
            }

            try
            {
                await _store.SaveAsync(_path, new GitHubCacheDocument(entries), CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonFileException)
            {
                _logger.LogWarning(exception, "Couldn't save the GitHub answer cache to {CacheFile}", _path);
            }
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose() => _lock.Dispose();

    private async Task<Dictionary<string, GitHubCacheEntry>> LoadAsync(CancellationToken cancellationToken)
    {
        if (_entries is not null)
        {
            return _entries;
        }

        try
        {
            var document = await _store.LoadAsync(_path, cancellationToken).ConfigureAwait(false);
            _entries = document is null ? [] : new Dictionary<string, GitHubCacheEntry>(document.Entries, StringComparer.Ordinal);
        }
        catch (JsonFileCorruptException exception)
        {
            _logger.LogWarning(exception, "The GitHub answer cache was unreadable and was moved to {BackupPath}", exception.BackupPath);
            _entries = [];
        }
        catch (JsonFileVersionTooNewException exception)
        {
            _logger.LogWarning(exception, "The GitHub answer cache was written by a newer QMM; it isn't used or saved");
            _entries = [];
            _readOnly = true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't read the GitHub answer cache {CacheFile}", _path);
            _entries = [];
        }

        return _entries;
    }
}