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
    /// The name of the list Save writes to, or <see langword="null" /> before the file was read. Once it was read, a list
    /// is always current ("Default" when no other is).
    /// </summary>
    string? Current { get; }

    /// <summary>
    /// The name of the current list, or "Default" before the file was read.
    /// </summary>
    string CurrentName { get; }

    /// <summary>
    /// The stored current list, or <see langword="null" /> before the file was read.
    /// </summary>
    ModList? CurrentList { get; }

    /// <summary>
    /// Why <c>modlists.json</c> couldn't be used (moved aside as corrupt, written by a newer QMM, or unreadable), or
    /// <see langword="null" />. After a newer or unreadable file, changes apply for this run but aren't saved.
    /// </summary>
    string? Problem { get; }

    /// <summary>
    /// Reads the file once; a call made while the read runs waits for it, later calls do nothing. A read that failed or
    /// was cancelled is repeated by the next call. When the file has no "Default" list (a clean install), an empty one is
    /// added and saved; when no stored list is current, "Default" becomes current.
    /// </summary>
    Task LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// The list named <paramref name="name" /> (ignoring case), or <see langword="null" />.
    /// </summary>
    ModList? Find(string name);

    /// <summary>
    /// Adds <paramref name="list" />, or replaces the list with its name, and saves; the current list stays as it is.
    /// Reads the file first if that hasn't happened yet.
    /// </summary>
    Task PutAsync(ModList list, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds <paramref name="list" />, or replaces the list with its name, makes it current and saves. Reads the file
    /// first if that hasn't happened yet.
    /// </summary>
    Task PutAsCurrentAsync(ModList list, CancellationToken cancellationToken = default);

    /// <summary>
    /// Makes the list named <paramref name="name" /> current and saves.
    /// </summary>
    Task SetCurrentAsync(string name, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether the list named <paramref name="name" /> is protected against renaming and deleting: "Default", the list
    /// QMM falls back to (ignoring case).
    /// </summary>
    bool IsProtected(string name);

    /// <summary>
    /// Renames the list named <paramref name="name" /> to <paramref name="newName" /> (trimmed), keeping it current if
    /// it was, and saves. A protected list, a missing one, or a new name another list has (ignoring case) is refused
    /// with an <see cref="ArgumentException" />. Reads the file first if that hasn't happened yet.
    /// </summary>
    Task RenameAsync(string name, string newName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the list named <paramref name="name" /> and saves. When it was current, "Default" (always there
    /// once the file was read) becomes current. A protected or missing list is refused with an
    /// <see cref="ArgumentException" />.
    /// Reads the file first if that hasn't happened yet.
    /// </summary>
    Task DeleteAsync(string name, CancellationToken cancellationToken = default);
}