using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Models;

namespace QMM.Core.ModUpdates.Abstractions;

/// <summary>
/// Updates the mods of one source kind (spec "Mod updates"). <see cref="IModUpdater" /> asks one per kind, in the order
/// they are registered: first each announces its tiles, then each updates; a new updatable kind adds its own. A pinned
/// mod keeps its copy even when a caller passes it.
/// </summary>
public interface IModSourceUpdater
{
    /// <summary>
    /// Reports each tile this kind will update among <paramref name="mods" /> as
    /// <see cref="ModUpdateItemStage.Waiting" />. Mods of other kinds are left alone.
    /// </summary>
    void ReportWaiting(IReadOnlyList<InstalledMod> mods, ModUpdateRunState run);

    /// <summary>
    /// Updates this kind's mods among <paramref name="mods" /> and records each tile's outcome in
    /// <paramref name="run" />. Mods of other kinds are left alone.
    /// </summary>
    Task UpdateAsync(
        IReadOnlyList<InstalledMod> mods,
        ModUpdateRunState run,
        IProgress<string>? progress,
        CancellationToken cancellationToken);
}