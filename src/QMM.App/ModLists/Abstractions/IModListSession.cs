using QMM.Core.ModLists.Models;

namespace QMM.App.ModLists.Abstractions;

/// <summary>
/// The named mod lists of this run: loaded once from <c>&lt;AppData&gt;/modlists.json</c>, changed here and saved
/// after every change.
/// </summary>
public interface IModListSession
{
    /// <summary>
    /// Raised after the lists or the current list changed.
    /// </summary>
    event EventHandler? Changed;

    /// <summary>
    /// The lists, in the order they were created.
    /// </summary>
    IReadOnlyList<ModList> Lists { get; }

    /// <summary>
    /// The name of the list Save writes to, or <see langword="null" /> before the first one.
    /// </summary>
    string? Current { get; }

    /// <summary>
    /// Reads the file once; later calls do nothing.
    /// </summary>
    Task LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// The list named <paramref name="name" /> (ignoring case), or <see langword="null" />.
    /// </summary>
    ModList? Find(string name);

    /// <summary>
    /// Adds <paramref name="list" />, or replaces the list with its name, optionally making it current, and saves.
    /// </summary>
    Task PutAsync(ModList list, bool makeCurrent, CancellationToken cancellationToken = default);

    /// <summary>
    /// Makes the list named <paramref name="name" /> current and saves.
    /// </summary>
    Task SetCurrentAsync(string name, CancellationToken cancellationToken = default);
}