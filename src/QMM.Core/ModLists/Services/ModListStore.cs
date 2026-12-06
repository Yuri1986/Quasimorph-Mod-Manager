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
    public async Task<ModListsDocument> LoadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var document = await _store.LoadAsync(_paths.ModListsFile, cancellationToken).ConfigureAwait(false);
            return document is null
                ? ModListsDocument.Empty
                : document with { Lists = document.Lists ?? [] };
        }
        catch (JsonFileException exception)
        {
            _logger.LogWarning(exception, "Couldn't read the mod lists from {ModListsFile}", _paths.ModListsFile);
            return ModListsDocument.Empty;
        }
    }

    /// <inheritdoc />
    public Task SaveAsync(ModListsDocument document, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        return _store.SaveAsync(_paths.ModListsFile, document, cancellationToken);
    }
}