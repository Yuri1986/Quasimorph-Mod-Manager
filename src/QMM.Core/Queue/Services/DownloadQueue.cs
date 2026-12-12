using Microsoft.Extensions.Logging;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Models;
using QMM.Core.Storage.Abstractions;
using QMM.Core.Storage.Exceptions;

namespace QMM.Core.Queue.Services;

/// <summary>
/// <see cref="IDownloadQueue" /> on <see cref="IJsonFileStore{T}" />. A lock serializes the changes and their saves.
/// A save that fails is logged, becomes the <see cref="Problem" /> until a save works, and the change is kept for this
/// run. A file that couldn't be read (written by a newer QMM, or locked) is never saved over during this run. A file
/// that holds entries without a source is copied aside under the backup name of a corrupt file, and its usable
/// entries are saved at once. A read that didn't end (cancelled) is repeated by the next load or change. Singleton: it holds the entries and owns the
/// lock (a disposable).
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
    private string? _loadProblem;
    private string? _saveProblem;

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
    public string? Problem => Volatile.Read(ref _saveProblem) ?? Volatile.Read(ref _loadProblem);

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
            current => current.Any(entry => entry.Key == key)
                ? [.. current.Select(entry => entry.Key == key ? entry with { Error = error } : entry)]
                : null,
            cancellationToken);
    }

    /// <inheritdoc />
    public Task MarkQueuedAsync(string key, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        return ChangeAsync(
            current => current.Any(entry => entry.Key == key)
                ? [.. current.Select(entry => entry.Key == key ? entry with { Error = null } : entry)]
                : null,
            cancellationToken);
    }

    /// <inheritdoc />
    public void Dispose() => _lock.Dispose();

    // A change that returns null changes nothing: it isn't saved, and Changed is raised only for the read that it
    // started. Every other answer is saved, also an equal list, so a save that failed is tried again.
    private async Task ChangeAsync(
        Func<IReadOnlyList<QueueEntry>, IReadOnlyList<QueueEntry>?> change,
        CancellationToken cancellationToken)
    {
        bool raise;
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var read = !_loaded;
            if (read)
            {
                await LoadCoreAsync(cancellationToken).ConfigureAwait(false);
            }

            var changed = change(_entries);
            raise = read || changed is not null;
            if (changed is not null)
            {
                Volatile.Write(ref _entries, changed);
                await SaveAsync().ConfigureAwait(false);
            }
        }
        finally
        {
            _lock.Release();
        }

        if (raise)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    // _loaded is set only once the read ended or its failure was handled, so a cancelled read is repeated and never
    // leaves an empty queue that the next change would save over the file.
    private async Task LoadCoreAsync(CancellationToken cancellationToken)
    {
        try
        {
            var document = await _store.LoadAsync(_paths.QueueFile, cancellationToken).ConfigureAwait(false);
            var all = document?.Entries ?? [];
            var usable = all.Where(entry => entry?.Source is not null).ToList();
            Volatile.Write(ref _entries, usable);
            var dropped = all.Count - usable.Count;
            if (dropped > 0)
            {
                await KeepUsableEntriesAsync(dropped).ConfigureAwait(false);
            }
        }
        catch (JsonFileCorruptException exception)
        {
            _logger.LogWarning(exception, "queue.json was unreadable and was moved to {BackupPath}; the queue starts empty", exception.BackupPath);
            Volatile.Write(ref _loadProblem, $"The download queue couldn't be read and starts empty. The old file was moved to {exception.BackupPath}.");
        }
        catch (JsonFileVersionTooNewException exception)
        {
            _logger.LogWarning(exception, "queue.json was written by a newer QMM; it is left alone");
            _readOnly = true;
            Volatile.Write(ref _loadProblem, $"{exception.Message} The download queue isn't saved until then.");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The file may be intact (locked by another program): saving the empty queue would lose it.
            _logger.LogWarning(exception, "Couldn't read queue.json; the queue starts empty and isn't saved during this run");
            _readOnly = true;
            Volatile.Write(ref _loadProblem, $"The download queue couldn't be read: {exception.Message} The download queue isn't saved until QMM is restarted.");
        }

        _loaded = true;
    }

    // Saving the usable entries deletes the others from the file, so the original is copied aside first, under the
    // name a corrupt file gets, and the usable entries are saved at once: the next start reads them without a note.
    // Without the copy the file is left alone for the run, like a locked one.
    private async Task KeepUsableEntriesAsync(int dropped)
    {
        string backupPath;
        try
        {
            backupPath = _store.CopyAside(_paths.QueueFile);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(
                exception,
                "queue.json has {DroppedCount} entries without a source, and it couldn't be copied aside; they are left out, and the queue isn't saved during this run",
                dropped);
            _readOnly = true;
            Volatile.Write(
                ref _loadProblem,
                $"{dropped} entries of the download queue couldn't be read and are left out. The file couldn't be copied aside ({exception.Message}), so the download queue isn't saved during this run.");
            return;
        }

        _logger.LogWarning(
            "queue.json has {DroppedCount} entries without a source; they are left out, and the original file was copied to {BackupPath}",
            dropped,
            backupPath);
        Volatile.Write(
            ref _loadProblem,
            $"{dropped} entries of the download queue couldn't be read and are left out. The original file was copied to {backupPath}.");
        await SaveAsync().ConfigureAwait(false);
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
            Volatile.Write(ref _saveProblem, null);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonFileException)
        {
            _logger.LogError(exception, "Couldn't save the download queue to {QueueFile}", _paths.QueueFile);
            Volatile.Write(ref _saveProblem, $"The download queue couldn't be saved: {exception.Message}");
        }
    }
}