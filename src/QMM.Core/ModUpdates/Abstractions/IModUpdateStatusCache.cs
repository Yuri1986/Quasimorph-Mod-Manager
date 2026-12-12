using QMM.Core.ModUpdates.Models;

namespace QMM.Core.ModUpdates.Abstractions;

/// <summary>
/// The newest versions the last update check found, by folder name (compared by
/// <see cref="QMM.Core.AppData.Abstractions.IAppDataLocation.PathComparison" />), so the library can show
/// "Update available", "Removed from Workshop" and "Release missing" between checks. Kept in memory only: the next
/// start checks again. Thread-safe.
/// </summary>
public interface IModUpdateStatusCache
{
    /// <summary>
    /// Raised after <see cref="Apply" /> or <see cref="Remove" /> changed what is known, on the thread that called it.
    /// </summary>
    event EventHandler? Changed;

    /// <summary>
    /// The newest version found for the mod in <paramref name="folder" />, or <see langword="null" /> when it wasn't
    /// checked (or its source couldn't be asked).
    /// </summary>
    RemoteModVersion? Get(string folder);

    /// <summary>
    /// Remembers the versions of <paramref name="result" />. A folder whose source answered without a version (in
    /// <see cref="ModUpdateCheckResult.Checked" /> only) forgets what an earlier check found. Folders whose source
    /// couldn't be asked keep it, so a failed request doesn't hide a known update.
    /// </summary>
    void Apply(ModUpdateCheckResult result);

    /// <summary>
    /// Forgets what was found for <paramref name="folder" /> (a removed mod).
    /// </summary>
    void Remove(string folder);
}