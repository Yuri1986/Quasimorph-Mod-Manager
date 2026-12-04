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
public sealed class ModListStore(IJsonFileStore<ModListsDocument> store, IAppDataPaths paths, ILogger<ModListStore> logger)
    : IModListStore
{
    /// <inheritdoc />
    public async Task<ModListsDocument> LoadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var document = await store.LoadAsync(paths.ModListsFile, cancellationToken);
            return document is null
                ? ModListsDocument.Empty
                : document with { Lists = document.Lists ?? [] };
        }
        catch (JsonFileException exception)
        {
            logger.LogWarning(exception, "Couldn't read the mod lists from {ModListsFile}", paths.ModListsFile);
            return ModListsDocument.Empty;
        }
    }

    /// <inheritdoc />
    public Task SaveAsync(ModListsDocument document, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        return store.SaveAsync(paths.ModListsFile, document, cancellationToken);
    }
}