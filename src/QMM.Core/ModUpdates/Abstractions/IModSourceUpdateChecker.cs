using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Models;

namespace QMM.Core.ModUpdates.Abstractions;

/// <summary>
/// Checks the mods of one source kind for newer versions (spec "Mod updates"). <see cref="IModUpdateChecker" /> asks
/// one per kind, in the order they are registered; a new updatable kind adds its own.
/// </summary>
public interface IModSourceUpdateChecker
{
    /// <summary>
    /// Asks the source for the newest version of each of its mods among <paramref name="mods" /> and records the answers
    /// (or why it couldn't be asked) in <paramref name="state" />. Mods of other kinds are left alone.
    /// </summary>
    Task CheckAsync(IReadOnlyList<InstalledMod> mods, ModUpdateCheckState state, CancellationToken cancellationToken);
}