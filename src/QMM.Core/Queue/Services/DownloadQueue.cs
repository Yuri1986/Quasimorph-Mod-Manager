using Microsoft.Extensions.Logging;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Models;
using QMM.Core.Storage.Abstractions;
using QMM.Core.Storage.Exceptions;

namespace QMM.Core.Queue.Services;

/// <summary>
/// <see cref="IDownloadQueue" /> on <see cref="IJsonFileStore{T}" />. A lock serializes the changes and their saves.
/// A save that fails is logged and the change is kept for this run. Singleton: it holds the entries and owns the lock
/// (a disposable).
/// </summary>
public sealed class DownloadQueue : IDownloadQueue, IDisposable
{
    private readonly IJsonFileStore<QueueDocument> _store;
    private readonly IAppDataPaths _paths;
    private readonly ILogger<DownloadQueue> _logger;
    private readonly SemaphoreSlim _lock = new(1, 1);

    private IReadOnlyList<QueueEntry> _entries = [];
    private bool _loaded;
    private bool _readOnly;

    public DownloadQueue(IJsonFileStore<QueueDocument> store, IAppDataPaths paths, ILogger<DownloadQueue> logger)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(logger);

        _store = store;
        _paths = paths;
        _logger = logger;
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public IReadOnlyList<QueueEntry> Entries => Volatile.Read(ref _entries);

    /// <inheritdoc />
    public string? Problem { get; private set; }

    /// <inheritdoc />
    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_loaded)
            {
                return;
            }

            await LoadCoreAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _lock.Release();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public async Task<QueueAddResult> AddAsync(IEnumerable<QueueEntry> entries, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entries);
        var added = new List<QueueEntry>();
        var duplicates = new List<QueueEntry>();
        await ChangeAsync(
            current =>
            {
                var keys = current.Select(entry => entry.Key).ToHashSet(StringComparer.Ordinal);
                foreach (var entry in entries)
                {
                    (keys.Add(entry.Key) ? added : duplicates).Add(entry);
                }

                return [.. current, .. added];
            },
            cancellationToken).ConfigureAwait(false);
        if (added.Count > 0 && _logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Queued {QueuedItems}", added.Select(entry => entry.Key).ToList());
        }

        return new QueueAddResult(added, duplicates);
    }

    /// <inheritdoc />
    public async Task RemoveAsync(IEnumerable<string> keys, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(keys);
        var wanted = keys.ToHashSet(StringComparer.Ordinal);
        List<string> removed = [];
        await ChangeAsync(
                current =>
                {
                    removed = [.. current.Select(entry => entry.Key).Where(wanted.Contains)];
                    return [.. current.Where(entry => !wanted.Contains(entry.Key))];
                },
                cancellationToken)
            .ConfigureAwait(false);
        if (removed.Count > 0 && _logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Removed {QueueItems} from the download queue", removed);
        }
    }

    /// <inheritdoc />
    public async Task ClearAsync(CancellationToken cancellationToken = default)
    {
        await ChangeAsync(_ => [], cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("Cleared the download queue");
    }

    /// <inheritdoc />
    public Task MarkFailedAsync(string key, string error, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(error);
        return ChangeAsync(
            current => [.. current.Select(entry => entry.Key == key ? entry with { Error = error } : entry)],
            cancellationToken);
    }

    /// <inheritdoc />
    public Task MarkQueuedAsync(string key, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        return ChangeAsync(
            current => [.. current.Select(entry => entry.Key == key ? entry with { Error = null } : entry)],
            cancellationToken);
    }

    /// <inheritdoc />
    public void Dispose() => _lock.Dispose();

    private async Task ChangeAsync(
        Func<IReadOnlyList<QueueEntry>, IReadOnlyList<QueueEntry>> change,
        CancellationToken cancellationToken)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!_loaded)
            {
                await LoadCoreAsync(cancellationToken).ConfigureAwait(false);
            }

            Volatile.Write(ref _entries, change(_entries));
            await SaveAsync().ConfigureAwait(false);
        }
        finally
        {
            _lock.Release();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private async Task LoadCoreAsync(CancellationToken cancellationToken)
    {
        _loaded = true;
        try
        {
            var document = await _store.LoadAsync(_paths.QueueFile, cancellationToken).ConfigureAwait(false);
            Volatile.Write(ref _entries, [.. (document?.Entries ?? []).Where(entry => entry?.Source is not null)]);
        }
        catch (JsonFileCorruptException exception)
        {
            _logger.LogWarning(exception, "queue.json was unreadable and was moved to {BackupPath}; the queue starts empty", exception.BackupPath);
            Problem = $"The download queue couldn't be read and starts empty. The old file was moved to {exception.BackupPath}.";
        }
        catch (JsonFileVersionTooNewException exception)
        {
            _logger.LogWarning(exception, "queue.json was written by a newer QMM; it is left alone");
            _readOnly = true;
            Problem = $"{exception.Message} The download queue isn't saved until then.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't read queue.json; the queue starts empty");
            Problem = $"The download queue couldn't be read: {exception.Message}";
        }
    }

    private async Task SaveAsync()
    {
        if (_readOnly)
        {
            return;
        }

        try
        {
            // Not cancellable: the change is already made in memory, so the file must follow it.
            await _store.SaveAsync(_paths.QueueFile, new QueueDocument(_entries), CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonFileException)
        {
            _logger.LogError(exception, "Couldn't save the download queue to {QueueFile}", _paths.QueueFile);
        }
    }
}