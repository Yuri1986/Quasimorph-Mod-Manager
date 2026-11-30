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

        return remote.Kind == RemoteModVersionKind.Available && remote.UpdatedAt is { } updatedAt && mod.Source switch
        {
            WorkshopModSource => mod.State?.TimeUpdated is { } baseline && updatedAt > baseline,
            GitHubModSource { Pinned: false } gitHub =>
                remote.Tag is { } tag
                && !string.Equals(tag, gitHub.Tag, StringComparison.Ordinal)
                && (gitHub.PublishedAt is not { } publishedAt || updatedAt > publishedAt),
            _ => false,
        };
    }
}