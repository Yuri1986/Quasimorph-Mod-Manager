using QMM.Core.Installation.Exceptions;
using QMM.Core.Installation.Models;

namespace QMM.Core.Installation.Abstractions;

/// <summary>
/// The install path's first steps, which only read and decide: the mods folder, the staged mod's root and manifest,
/// the target folder and the duplicates. Nothing changes on disk.
/// </summary>
public interface IInstallPlanner
{
    /// <summary>
    /// Plans the install of <paramref name="source" />.
    /// </summary>
    /// <exception cref="ModInstallException">
    /// The mods folder is missing, or a read failed (the mod, the mods folder, <c>state.json</c>).
    /// </exception>
    Task<InstallPlan> PlanAsync(IModSource source, CancellationToken cancellationToken = default);
}