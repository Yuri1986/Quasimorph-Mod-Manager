using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Abstractions;
using QMM.Core.ModUpdates.Models;

namespace QMM.Core.ModUpdates.Services;

/// <summary>
/// <see cref="IModVersionComparer" />: only an available version can be an update, only for a mod that isn't pinned;
/// whether it is newer is the source's own rule (<see cref="ModSource.IsUpdatedBy" />).
/// </summary>
public sealed class ModVersionComparer : IModVersionComparer
{
    /// <inheritdoc />
    public bool IsOutdated(InstalledMod mod, RemoteModVersion remote)
    {
        ArgumentNullException.ThrowIfNull(mod);
        ArgumentNullException.ThrowIfNull(remote);

        return !mod.Source.IsPinned && IsNewer(mod, remote);
    }

    /// <inheritdoc />
    public bool IsNewer(InstalledMod mod, RemoteModVersion remote)
    {
        ArgumentNullException.ThrowIfNull(mod);
        ArgumentNullException.ThrowIfNull(remote);

        return remote.Kind == RemoteModVersionKind.Available && remote.UpdatedAt is not null && mod.Source.IsUpdatedBy(remote, mod.State);
    }

    /// <inheritdoc />
    public bool IsNewerRelease(GitHubModSource installed, string tag, DateTimeOffset publishedAt)
    {
        ArgumentNullException.ThrowIfNull(installed);
        ArgumentNullException.ThrowIfNull(tag);

        return installed.IsUpdatedByRelease(tag, publishedAt);
    }
}