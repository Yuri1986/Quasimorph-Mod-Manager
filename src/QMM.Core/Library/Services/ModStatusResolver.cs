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
public sealed class ModStatusResolver : IModStatusResolver
{
    private readonly IModUpdateStatusCache _updates;
    private readonly IModVersionComparer _comparer;

    public ModStatusResolver(IModUpdateStatusCache updates, IModVersionComparer comparer)
    {
        ArgumentNullException.ThrowIfNull(updates);
        ArgumentNullException.ThrowIfNull(comparer);
        _updates = updates;
        _comparer = comparer;
    }

    /// <inheritdoc />
    public ModStatus Resolve(InstalledMod mod, ModLoadOrder? loadOrder)
    {
        ArgumentNullException.ThrowIfNull(mod);

        return mod.Source switch
        {
            _ when IsDisabled(mod, loadOrder) => ModStatus.Disabled,
            // The Workshop arms are the statuses only the Workshop has: update checks still read a pinned Workshop
            // item, so its ban and a newer version show; a release of a pinned GitHub mod is never checked.
            WorkshopModSource when _updates.Get(mod.Folder) is { Kind: RemoteModVersionKind.Banned } => ModStatus.BannedOnWorkshop,
            WorkshopModSource { Pinned: true } => _updates.Get(mod.Folder) is { } remote && _comparer.IsNewer(mod, remote)
                ? ModStatus.PinnedUpdateAvailable
                : ModStatus.Pinned,
            { IsPinned: true } => ModStatus.Pinned,
            WorkshopModSource when mod.State?.TimeUpdated is null => ModStatus.UnknownBaseline,
            { IsUpdatable: true } => FromLastCheck(mod),
            _ => ModStatus.NotUpdatable,
        };
    }

    private static bool IsDisabled(InstalledMod mod, ModLoadOrder? loadOrder) =>
        mod.UniqueModName is { } name
        && loadOrder is not null
        && loadOrder.Disabled.Contains(name, StringComparer.Ordinal);

    private ModStatus FromLastCheck(InstalledMod mod) => _updates.Get(mod.Folder) switch
    {
        { Kind: RemoteModVersionKind.RemovedFromWorkshop } when mod.Source is WorkshopModSource => ModStatus.RemovedFromWorkshop,
        { Kind: RemoteModVersionKind.ReleaseMissing } when mod.Source is GitHubModSource => ModStatus.ReleaseMissing,
        { } remote when _comparer.IsOutdated(mod, remote) => ModStatus.UpdateAvailable,
        _ => ModStatus.UpToDate,
    };
}