using QMM.Core.ModLists.Models;

namespace QMM.Core.ModLists.Abstractions;

/// <summary>
/// Loads and saves <c>&lt;AppData&gt;/modlists.json</c>.
/// </summary>
public interface IModListStore
{
    /// <summary>
    /// The saved lists, or <see cref="ModListsDocument.Empty" /> when there is no file yet or it couldn't be read (a
    /// corrupt file is moved aside and logged).
    /// </summary>
    Task<ModListsDocument> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves <paramref name="document" /> atomically.
    /// </summary>
    Task SaveAsync(ModListsDocument document, CancellationToken cancellationToken = default);
}