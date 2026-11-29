using QMM.Core.Import.Models;

namespace QMM.App.Import.Abstractions;

/// <summary>
/// Picks which mods of an import to install.
/// </summary>
public interface IModRootSelector
{
    /// <summary>
    /// Returns the only mod when there is one; otherwise asks the user in a list with checkboxes.
    /// </summary>
    /// <returns>The mods to install, in the package's order; empty when the user cancelled.</returns>
    Task<IReadOnlyList<FoundModRoot>> SelectAsync(ImportPackage package);
}