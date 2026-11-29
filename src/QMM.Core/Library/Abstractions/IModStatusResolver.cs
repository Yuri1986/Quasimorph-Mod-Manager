using QMM.Core.Library.Models;

namespace QMM.Core.Library.Abstractions;

/// <summary>
/// Works out the status the library shows for a mod from what is known without a network check.
/// </summary>
public interface IModStatusResolver
{
    /// <summary>
    /// Returns <see cref="ModStatus.Disabled" /> for a mod in <paramref name="loadOrder" />'s <c>Disabled</c> list;
    /// otherwise <see cref="ModStatus.NotUpdatable" /> for archive and manual mods,
    /// <see cref="ModStatus.UnknownBaseline" /> for a Workshop mod without a recorded <c>timeUpdated</c>, and
    /// <see cref="ModStatus.UpToDate" /> for the rest. Without a load order no mod counts as disabled.
    /// </summary>
    ModStatus Resolve(InstalledMod mod, ModLoadOrder? loadOrder);
}