using QMM.Core.Library.Models;
using QMM.Core.ModPrefs.Exceptions;
using QMM.Core.ModPrefs.Models;

namespace QMM.Core.ModPrefs.Abstractions;

/// <summary>
/// Reads and writes the game's <c>modprefs.json</c> in the Game data folder (spec "Enable, disable and load order",
/// writing <c>modprefs.json</c>). Every write keeps unknown keys, makes a timestamped backup first (the last 10 are
/// kept) and replaces the file atomically. Thread-safe: writes are serialized.
/// </summary>
public interface IModPrefsStore
{
    /// <summary>
    /// Reads <c>Order</c> and <c>Disabled</c>.
    /// </summary>
    /// <returns>
    /// <see langword="null" /> when the Game data folder setting is empty. Empty lists when the folder is set but
    /// <c>modprefs.json</c> doesn't exist, or has no such keys.
    /// </returns>
    /// <exception cref="ModPrefsUnreadableException">
    /// The file can't be read (locked, no permission) or isn't a JSON object with string lists.
    /// </exception>
    Task<ModLoadOrder?> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the file, applies <paramref name="change" /> and writes the result, unless nothing changed. A missing
    /// file is created.
    /// </summary>
    /// <returns>
    /// <see cref="ModPrefsUpdateOutcome.NotConfigured" /> when the Game data folder setting is empty (nothing is read or
    /// written then); otherwise whether the change gave <c>Order</c> or <c>Disabled</c> new content, with the load order
    /// it produced.
    /// </returns>
    /// <exception cref="ModPrefsUnreadableException">The file can't be read; it is left as it is.</exception>
    Task<ModPrefsUpdate> UpdateAsync(Func<ModLoadOrder, ModLoadOrder> change, CancellationToken cancellationToken = default);
}