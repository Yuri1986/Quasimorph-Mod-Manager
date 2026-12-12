using Microsoft.Extensions.Logging;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Storage.Abstractions;
using QMM.Core.Storage.Exceptions;

namespace QMM.Core.Library.Services;

/// <summary>
/// <see cref="IModStateStore" /> on <see cref="IJsonFileStore{T}" />. A lock serializes the read-modify-write of
/// <see cref="SetAsync" />, <see cref="UpdateAsync" /> and <see cref="RemoveAsync" />, so concurrent installs don't lose each other's entries.
/// Folder names are compared the way the OS compares paths (<see cref="IAppDataLocation.PathComparison" />), so on Linux
/// <c>Mod</c> and <c>mod</c> keep separate entries. Singleton: it owns that lock (a disposable).
/// </summary>
public sealed class ModStateStore : IModStateStore, IDisposable
{
    private readonly IJsonFileStore<ModStateDocument> _store;
    private readonly IAppDataPaths _paths;
    private readonly ILogger<ModStateStore> _logger;
    private readonly StringComparer _folderComparer;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public ModStateStore(
        IJsonFileStore<ModStateDocument> store,
        IAppDataPaths paths,
        IAppDataLocation location,
        ILogger<ModStateStore> logger)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(location);
        ArgumentNullException.ThrowIfNull(logger);

        _store = store;
        _paths = paths;
        _folderComparer = StringComparer.FromComparison(location.PathComparison);
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<string, ModStateEntry>> LoadAsync(CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await ReadAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <inheritdoc />
    public async Task SetAsync(ModStateEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentException.ThrowIfNullOrWhiteSpace(entry.Folder, nameof(entry));

        await ChangeAsync(
                entries =>
                {
                    entries[entry.Folder] = entry;
                    return true;
                },
                cancellationToken)
            .ConfigureAwait(false);
        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("Recorded state for {ModFolder}", entry.Folder);
        }
    }

    /// <inheritdoc />
    public async Task RemoveAsync(string folder, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);

        await ChangeAsync(
                entries =>
                {
                    entries.Remove(folder);
                    return true;
                },
                cancellationToken)
            .ConfigureAwait(false);
        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("Removed state for {ModFolder}", folder);
        }
    }

    /// <inheritdoc />
    public async Task<ModStateEntry?> UpdateAsync(
        string folder,
        Func<ModStateEntry, ModStateEntry?> change,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        ArgumentNullException.ThrowIfNull(change);

        ModStateEntry? stored = null;
        await ChangeAsync(
                entries =>
                {
                    if (!entries.TryGetValue(folder, out var entry) || change(entry) is not { } changed)
                    {
                        return false;
                    }

                    stored = changed with { Folder = entry.Folder };
                    entries[entry.Folder] = stored;
                    return true;
                },
                cancellationToken)
            .ConfigureAwait(false);
        if (stored is not null && _logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("Recorded state for {ModFolder}", stored.Folder);
        }

        return stored;
    }

    /// <inheritdoc />
    public void Dispose() => _lock.Dispose();

    // Writes the file only when change says it changed something.
    private async Task ChangeAsync(Func<Dictionary<string, ModStateEntry>, bool> change, CancellationToken cancellationToken)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var entries = await ReadAsync(cancellationToken).ConfigureAwait(false);
            if (change(entries))
            {
                await _store.SaveAsync(_paths.StateFile, new ModStateDocument(entries), cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task<Dictionary<string, ModStateEntry>> ReadAsync(CancellationToken cancellationToken)
    {
        var entries = new Dictionary<string, ModStateEntry>(_folderComparer);
        ModStateDocument? document;
        try
        {
            document = await _store.LoadAsync(_paths.StateFile, cancellationToken).ConfigureAwait(false);
        }
        catch (JsonFileCorruptException exception)
        {
            _logger.LogWarning(
                exception,
                "state.json was unreadable and was moved to {BackupPath}; mods are detected from their folder names",
                exception.BackupPath);
            return entries;
        }

        foreach (var (folder, entry) in document?.Mods ?? new Dictionary<string, ModStateEntry>())
        {
            // state.json can be edited by hand: the key is the folder name, and an entry without a source is dropped.
            if (string.IsNullOrWhiteSpace(folder) || entry?.Source is null)
            {
                _logger.LogWarning("Ignored an incomplete state.json entry for {ModFolder}", folder);
                continue;
            }

            entries[folder] = entry with
            {
                Folder = folder,
                Title = string.IsNullOrWhiteSpace(entry.Title) ? folder : entry.Title,
                UniqueModName = entry.UniqueModName ?? string.Empty,
            };
        }

        return entries;
    }
}