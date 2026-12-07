using Microsoft.Extensions.Logging;

using QMM.Core.AppData.Abstractions;
using QMM.Core.ModLists.Abstractions;
using QMM.Core.ModLists.Models;
using QMM.Core.Storage.Abstractions;
using QMM.Core.Storage.Exceptions;

namespace QMM.Core.ModLists.Services;

/// <summary>
/// <see cref="IModListStore" /> on <see cref="IJsonFileStore{T}" />.
/// </summary>
public sealed class ModListStore : IModListStore
{
    private readonly IJsonFileStore<ModListsDocument> _store;
    private readonly IAppDataPaths _paths;
    private readonly ILogger<ModListStore> _logger;

    public ModListStore(IJsonFileStore<ModListsDocument> store, IAppDataPaths paths, ILogger<ModListStore> logger)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(logger);
        _store = store;
        _paths = paths;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ModListsLoadResult> LoadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var document = await _store.LoadAsync(_paths.ModListsFile, cancellationToken).ConfigureAwait(false);
            return document is null
                ? new ModListsLoadResult(ModListsDocument.Empty, ModListsLoadStatus.Missing, null)
                : new ModListsLoadResult(document with { Lists = document.Lists ?? [] }, ModListsLoadStatus.Loaded, null);
        }
        catch (JsonFileCorruptException exception)
        {
            _logger.LogWarning(exception, "modlists.json was unreadable and was moved to {BackupPath}; there are no mod lists", exception.BackupPath);
            return Failed(
                ModListsLoadStatus.Corrupt,
                $"The mod lists couldn't be read and start empty. The old file was moved to {exception.BackupPath}.");
        }
        catch (JsonFileVersionTooNewException exception)
        {
            _logger.LogWarning(exception, "modlists.json was written by a newer QMM; it is left alone");
            return Failed(ModListsLoadStatus.TooNew, $"{exception.Message} The mod lists aren't saved until then.");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't read the mod lists from {ModListsFile}; they aren't saved during this run", _paths.ModListsFile);
            return Failed(
                ModListsLoadStatus.Unreadable,
                $"The mod lists couldn't be read: {exception.Message} The mod lists aren't saved until QMM is restarted.");
        }
    }

    /// <inheritdoc />
    public Task SaveAsync(ModListsDocument document, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        return _store.SaveAsync(_paths.ModListsFile, document, cancellationToken);
    }

    private static ModListsLoadResult Failed(ModListsLoadStatus status, string problem) =>
        new(ModListsDocument.Empty, status, problem);
}