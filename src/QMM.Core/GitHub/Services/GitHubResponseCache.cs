using Microsoft.Extensions.Logging;

using QMM.Core.AppData.Abstractions;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.Storage.Abstractions;
using QMM.Core.Storage.Exceptions;
using QMM.Core.Time.Abstractions;

namespace QMM.Core.GitHub.Services;

/// <summary>
/// <see cref="IGitHubResponseCache" /> in <c>&lt;AppData&gt;/github-cache.json</c>, read once and saved after each
/// change. Each entry is stamped when it is stored or returned (a read saves a stamp older than
/// <see cref="StampSaveInterval" />); a save after a change drops entries unused for
/// <see cref="MaxUnusedAge" /> and then the least recently used beyond <see cref="MaxEntries" />. Entries from a file
/// without stamps count as used when the file is read. A corrupt file is moved aside by the store; a file written by a
/// newer QMM, or one that can't be read (locked, no access), is left alone. Either way the cache starts empty, and in
/// the last two cases isn't saved during this run.
/// </summary>
public sealed class GitHubResponseCache : IGitHubResponseCache, IDisposable
{
    /// <summary>
    /// The cache's file name in <c>&lt;AppData&gt;</c>.
    /// </summary>
    public const string FileName = "github-cache.json";

    /// <summary>
    /// The most entries a save keeps.
    /// </summary>
    public const int MaxEntries = 200;

    /// <summary>
    /// How long an entry may go unused before a save drops it.
    /// </summary>
    public static readonly TimeSpan MaxUnusedAge = TimeSpan.FromDays(30);

    /// <summary>
    /// How old an entry's saved stamp may get before a read saves the new one.
    /// </summary>
    public static readonly TimeSpan StampSaveInterval = TimeSpan.FromDays(1);

    private readonly IJsonFileStore<GitHubCacheDocument> _store;
    private readonly IClock _clock;
    private readonly ILogger<GitHubResponseCache> _logger;
    private readonly string _path;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private Dictionary<string, GitHubCacheEntry>? _entries;
    private bool _readOnly;

    public GitHubResponseCache(
        IJsonFileStore<GitHubCacheDocument> store,
        IClock clock,
        IAppDataPaths paths,
        ILogger<GitHubResponseCache> logger)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(logger);
        _store = store;
        _clock = clock;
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
            var entries = await LoadAsync(cancellationToken).ConfigureAwait(false);
            if (!entries.TryGetValue(url, out var entry))
            {
                return null;
            }

            var now = _clock.UtcNow;
            var stampIsStale = now - entry.LastUsedUtc >= StampSaveInterval;
            entry = entry with { LastUsedUtc = now };
            entries[url] = entry;

            // A 304 answer stores nothing, so a read saves its stamp itself, at most once per interval for an entry.
            // Otherwise an entry read every day would look unused to the next run and be dropped.
            if (stampIsStale)
            {
                await SaveQuietlyAsync(entries).ConfigureAwait(false);
            }

            return entry;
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
            var now = _clock.UtcNow;
            entries[url] = entry with { LastUsedUtc = now };
            Prune(entries, now);
            await SaveQuietlyAsync(entries).ConfigureAwait(false);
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
            var now = _clock.UtcNow;
            _entries = document is null
                ? []
                : document.Entries.ToDictionary(
                    pair => pair.Key,
                    pair => pair.Value.LastUsedUtc is null ? pair.Value with { LastUsedUtc = now } : pair.Value,
                    StringComparer.Ordinal);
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
            // A store never writes over what it couldn't read.
            _logger.LogWarning(exception, "Couldn't read the GitHub answer cache {CacheFile}; it isn't saved during this run", _path);
            _entries = [];
            _readOnly = true;
        }

        return _entries;
    }

    private async Task SaveQuietlyAsync(Dictionary<string, GitHubCacheEntry> entries)
    {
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

    private void Prune(Dictionary<string, GitHubCacheEntry> entries, DateTimeOffset now)
    {
        var oldest = now - MaxUnusedAge;
        var drop = entries
            .Where(pair => pair.Value.LastUsedUtc < oldest)
            .Select(pair => pair.Key)
            .Concat(entries
                .Where(pair => pair.Value.LastUsedUtc >= oldest)
                .OrderByDescending(pair => pair.Value.LastUsedUtc)
                .ThenBy(pair => pair.Key, StringComparer.Ordinal)
                .Skip(MaxEntries)
                .Select(pair => pair.Key))
            .ToList();
        foreach (var url in drop)
        {
            entries.Remove(url);
        }

        if (drop.Count > 0 && _logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("Dropped {EntryCount} unused answers from the GitHub answer cache", drop.Count);
        }
    }
}