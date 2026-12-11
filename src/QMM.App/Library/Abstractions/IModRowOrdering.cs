using QMM.App.Library.ViewModels;
using QMM.Core.Library.Models;

namespace QMM.App.Library.Abstractions;

/// <summary>
/// Sorts the Inactive list's rows (issue #177): mods that can be activated first, then by the chosen key and direction,
/// with mods that have no value for the key last in either direction and ties broken by name.
/// </summary>
public interface IModRowOrdering
{
    /// <summary>
    /// <paramref name="rows" /> in <paramref name="order" />. <paramref name="authors" /> holds the known authors' names
    /// by mod folder; a folder it lacks has no known author.
    /// </summary>
    IReadOnlyList<ModRowViewModel> Sort(
        IEnumerable<ModRowViewModel> rows,
        ModSortOrder order,
        IReadOnlyDictionary<string, string> authors);
}