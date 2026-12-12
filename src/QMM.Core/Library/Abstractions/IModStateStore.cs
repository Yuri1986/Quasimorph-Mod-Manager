using QMM.Core.Library.Models;
using QMM.Core.Storage.Exceptions;

namespace QMM.Core.Library.Abstractions;

/// <summary>
/// Reads and writes <c>&lt;AppData&gt;/state.json</c> (spec Rule 1). Folder names are matched the way the OS compares
/// paths: ignoring case on Windows, exactly on Linux (where <c>Mod</c> and <c>mod</c> are two folders). Each call
/// reads the file again, so edits made while QMM runs are picked up.
/// </summary>
public interface IModStateStore
{
    /// <summary>
    /// Returns every entry, keyed by folder name (compared as the OS compares paths). A missing file gives an empty
    /// result. A corrupt file is moved aside (see <see cref="JsonFileCorruptException" />), logged, and gives an empty
    /// result, so detection falls back to folder names.
    /// </summary>
    /// <exception cref="JsonFileVersionTooNewException">The file was written by a newer QMM.</exception>
    Task<IReadOnlyDictionary<string, ModStateEntry>> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds or replaces the entry for <see cref="ModStateEntry.Folder" />.
    /// </summary>
    Task SetAsync(ModStateEntry entry, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the entry for <paramref name="folder" />, applies <paramref name="change" /> and stores the result, all under
    /// the store's lock, so no other write of the file can land between the read and the write.
    /// </summary>
    /// <param name="folder">The entry's folder name.</param>
    /// <param name="change">
    /// Returns the changed entry (its folder stays <paramref name="folder" />), or <see langword="null" /> to leave the
    /// file unchanged.
    /// </param>
    /// <param name="cancellationToken">Cancels the wait for the lock and the read.</param>
    /// <returns>
    /// The stored entry, or <see langword="null" /> when there is no entry for <paramref name="folder" /> or
    /// <paramref name="change" /> returned <see langword="null" />; nothing is written then.
    /// </returns>
    Task<ModStateEntry?> UpdateAsync(
        string folder,
        Func<ModStateEntry, ModStateEntry?> change,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes the entry for <paramref name="folder" />, if there is one.
    /// </summary>
    Task RemoveAsync(string folder, CancellationToken cancellationToken = default);
}