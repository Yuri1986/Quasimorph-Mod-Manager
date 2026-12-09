using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Abstractions;
using QMM.Core.ModUpdates.Models;

namespace QMM.Core.ModUpdates.Services;

/// <summary>
/// <see cref="IModVersionComparer" /> for Workshop and GitHub sources.
/// </summary>
public sealed class ModVersionComparer : IModVersionComparer
{
    /// <inheritdoc />
    public bool IsOutdated(InstalledMod mod, RemoteModVersion remote)
    {
        ArgumentNullException.ThrowIfNull(mod);
        ArgumentNullException.ThrowIfNull(remote);

        return mod.Source is not (WorkshopModSource { Pinned: true } or GitHubModSource { Pinned: true }) && IsNewer(mod, remote);
    }

    /// <inheritdoc />
    public bool IsNewer(InstalledMod mod, RemoteModVersion remote)
    {
        ArgumentNullException.ThrowIfNull(mod);
        ArgumentNullException.ThrowIfNull(remote);

        return remote.Kind == RemoteModVersionKind.Available && remote.UpdatedAt is { } updatedAt && mod.Source switch
        {
            WorkshopModSource => mod.State?.TimeUpdated is { } baseline && updatedAt > baseline,
            GitHubModSource gitHub => remote.Tag is { } tag && IsNewerRelease(gitHub, tag, updatedAt),
            _ => false,
        };
    }

    /// <inheritdoc />
    public bool IsNewerRelease(GitHubModSource installed, string tag, DateTimeOffset publishedAt)
    {
        ArgumentNullException.ThrowIfNull(installed);
        ArgumentNullException.ThrowIfNull(tag);

        return !string.Equals(tag, installed.Tag, StringComparison.Ordinal)
            && (installed.PublishedAt is not { } installedAt || publishedAt > installedAt);
    }
}