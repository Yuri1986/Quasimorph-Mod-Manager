using QMM.Core.ModLists.Models;

namespace QMM.Core.ModLists.Abstractions;

/// <summary>
/// Loads and saves <c>&lt;AppData&gt;/modlists.json</c>.
/// </summary>
public interface IModListStore
{
    /// <summary>
    /// Reads the saved lists. A missing file means no lists. A corrupt file is moved aside, and one written by a newer
    /// QMM or that can't be read is left alone; each of these means no lists, with the problem on the result.
    /// </summary>
    Task<ModListsLoadResult> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves <paramref name="document" /> atomically.
    /// </summary>
    Task SaveAsync(ModListsDocument document, CancellationToken cancellationToken = default);
}