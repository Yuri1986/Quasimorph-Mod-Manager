using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Abstractions;
using QMM.Core.ModUpdates.Models;

namespace QMM.Core.Library.Services;

/// <summary>
/// <see cref="IModStatusResolver" /> over the mod's source, its state entry, the game's disable list and the newest
/// versions the last update check found (<see cref="IModUpdateStatusCache" />), compared by
/// <see cref="IModVersionComparer" />.
/// </summary>
public sealed class ModStatusResolver(IModUpdateStatusCache updates, IModVersionComparer comparer) : IModStatusResolver
{
    /// <inheritdoc />
    public ModStatus Resolve(InstalledMod mod, ModLoadOrder? loadOrder)
    {
        ArgumentNullException.ThrowIfNull(mod);

        return mod.Source switch
        {
            _ when IsDisabled(mod, loadOrder) => ModStatus.Disabled,
            GitHubModSource { Pinned: true } => ModStatus.Pinned,
            WorkshopModSource when updates.Get(mod.Folder) is { Kind: RemoteModVersionKind.Banned } => ModStatus.BannedOnWorkshop,
            WorkshopModSource when mod.State?.TimeUpdated is null => ModStatus.UnknownBaseline,
            WorkshopModSource or GitHubModSource => FromLastCheck(mod),
            _ => ModStatus.NotUpdatable,
        };
    }

    private static bool IsDisabled(InstalledMod mod, ModLoadOrder? loadOrder) =>
        mod.UniqueModName is { } name
        && loadOrder is not null
        && loadOrder.Disabled.Contains(name, StringComparer.Ordinal);

    private ModStatus FromLastCheck(InstalledMod mod) => updates.Get(mod.Folder) switch
    {
        { Kind: RemoteModVersionKind.RemovedFromWorkshop } when mod.Source is WorkshopModSource => ModStatus.RemovedFromWorkshop,
        { Kind: RemoteModVersionKind.ReleaseMissing } when mod.Source is GitHubModSource => ModStatus.ReleaseMissing,
        { } remote when comparer.IsOutdated(mod, remote) => ModStatus.UpdateAvailable,
        _ => ModStatus.UpToDate,
    };
}