using QMM.Core.SelfRemoval.Models;

namespace QMM.Core.SelfRemoval.Abstractions;

/// <summary>
/// "Remove QMM from this computer" (ADR 0014): on Windows it starts the installer's uninstaller, on Linux it removes
/// QMM's desktop entries and, if asked, its data and the AppImage. QMM exits afterwards. Installed mods are never
/// touched.
/// </summary>
public interface IQmmRemoval
{
    /// <summary>
    /// What can be removed for the running copy.
    /// </summary>
    QmmRemovalOptions GetOptions();

    /// <summary>
    /// Removes the copy as <paramref name="request" /> asks. With <see cref="QmmRemovalKind.Uninstaller" /> it only
    /// starts the uninstaller. When it returns, the removal has been done or started.
    /// </summary>
    /// <exception cref="Exceptions.QmmRemovalIncompleteException">
    /// The desktop entries are gone, but something else couldn't be deleted; the message names what remains.
    /// </exception>
    /// <exception cref="IOException">
    /// Something couldn't be deleted, or the uninstaller couldn't be started or no longer exists (so with
    /// <see cref="QmmRemovalKind.NotInstalled" /> it throws: there is nothing to start).
    /// </exception>
    /// <exception cref="UnauthorizedAccessException">The user may not delete something.</exception>
    Task RemoveAsync(QmmRemovalRequest request, CancellationToken cancellationToken = default);
}