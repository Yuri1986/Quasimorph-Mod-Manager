using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.Core.Library.Services;

/// <summary>
/// <see cref="IModStatusResolver" /> over the mod's source, its state entry and the game's disable list.
/// </summary>
public sealed class ModStatusResolver : IModStatusResolver
{
    /// <inheritdoc />
    public ModStatus Resolve(InstalledMod mod, ModLoadOrder? loadOrder)
    {
        ArgumentNullException.ThrowIfNull(mod);

        return mod.Source switch
        {
            _ when IsDisabled(mod, loadOrder) => ModStatus.Disabled,
            WorkshopModSource when mod.State?.TimeUpdated is null => ModStatus.UnknownBaseline,
            WorkshopModSource or GitHubModSource => ModStatus.UpToDate,
            _ => ModStatus.NotUpdatable,
        };
    }

    private static bool IsDisabled(InstalledMod mod, ModLoadOrder? loadOrder) =>
        mod.UniqueModName is { } name
        && loadOrder is not null
        && loadOrder.Disabled.Contains(name, StringComparer.Ordinal);
}