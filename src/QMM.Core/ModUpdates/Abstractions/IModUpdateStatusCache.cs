using QMM.Core.ModUpdates.Models;

namespace QMM.Core.ModUpdates.Abstractions;

/// <summary>
/// The newest versions the last update check found, by folder name (case-insensitive), so the library can show
/// "Update available", "Removed from Workshop" and "Release missing" between checks. Kept in memory only: the next
/// start checks again. Thread-safe.
/// </summary>
public interface IModUpdateStatusCache
{
    /// <summary>
    /// Raised after <see cref="Apply" /> changed what is known, on the thread that called it.
    /// </summary>
    event EventHandler? Changed;

    /// <summary>
    /// The newest version found for the mod in <paramref name="folder" />, or <see langword="null" /> when it wasn't
    /// checked (or its source couldn't be asked).
    /// </summary>
    RemoteModVersion? Get(string folder);

    /// <summary>
    /// Remembers the versions of <paramref name="result" />. Folders the check didn't answer for keep what an earlier
    /// check found, so a failed request doesn't hide a known update.
    /// </summary>
    void Apply(ModUpdateCheckResult result);
}