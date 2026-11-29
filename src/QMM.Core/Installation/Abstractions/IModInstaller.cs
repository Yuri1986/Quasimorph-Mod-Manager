using QMM.Core.Installation.Exceptions;
using QMM.Core.Installation.Models;

namespace QMM.Core.Installation.Abstractions;

/// <summary>
/// The one install path every source uses (spec "Install path", steps 2–9, and Rules 2–4): find the mod root, choose
/// the target folder, run the duplicate check, swap the folder in safely while keeping the user's files, record
/// state, append to <c>Order</c>, report missing dependencies and let the source clean up. The caller has already
/// passed the operation guard.
/// </summary>
public interface IModInstaller
{
    /// <summary>
    /// Installs <paramref name="source" /> into the mods folder.
    /// </summary>
    /// <returns>What was done, or <see cref="ModInstallStatus.Cancelled" /> when the user cancelled the duplicate
    /// check (nothing changed then).</returns>
    /// <exception cref="ModInstallException">The mod couldn't be installed; the mods folder is as it was.</exception>
    /// <exception cref="OperationCanceledException">Cancelled before the swap finished; nothing changed.</exception>
    Task<ModInstallResult> InstallAsync(IModSource source, CancellationToken cancellationToken = default);
}