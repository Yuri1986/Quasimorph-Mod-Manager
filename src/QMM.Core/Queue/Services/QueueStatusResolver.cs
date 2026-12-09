using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Abstractions;
using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Models;

namespace QMM.Core.Queue.Services;

/// <summary>
/// <see cref="IQueueStatusResolver" /> that matches Workshop entries to folders by Workshop ID (from state or the
/// folder name), and GitHub entries by owner and repository (from state). A GitHub entry is an update by
/// <see cref="IModVersionComparer.IsNewerRelease" />: another tag, published later or over a release of unknown date
/// (spec "Mod updates", GitHub check).
/// </summary>
public sealed class QueueStatusResolver : IQueueStatusResolver
{
    private readonly IModVersionComparer _comparer;

    public QueueStatusResolver(IModVersionComparer comparer)
    {
        ArgumentNullException.ThrowIfNull(comparer);
        _comparer = comparer;
    }

    /// <inheritdoc />
    public QueueEntryStatus Resolve(QueueEntry entry, IReadOnlyList<InstalledMod> mods)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(mods);
        return entry.Error is not null
            ? QueueEntryStatus.Failed
            : entry.Source is GitHubModSource gitHub ? ResolveGitHub(gitHub, mods) : ResolveWorkshop(entry, mods);
    }

    private static QueueEntryStatus ResolveWorkshop(QueueEntry entry, IReadOnlyList<InstalledMod> mods)
    {
        return entry.WorkshopId is not { } id
            || mods.FirstOrDefault(mod => mod.Source is WorkshopModSource workshop && workshop.WorkshopId == id) is not { } installed
            ? QueueEntryStatus.Queued
            : installed.Source is WorkshopModSource { Pinned: true }
            ? QueueEntryStatus.Pinned
            : entry.TimeUpdated is { } queued && installed.State?.TimeUpdated is { } baseline && baseline < queued
            ? QueueEntryStatus.UpdateAvailable
            : QueueEntryStatus.Installed;
    }

    private QueueEntryStatus ResolveGitHub(GitHubModSource queued, IReadOnlyList<InstalledMod> mods)
    {
        var installed = mods
            .Select(mod => mod.Source as GitHubModSource)
            .FirstOrDefault(source => source is not null
                && string.Equals(source.Owner, queued.Owner, StringComparison.OrdinalIgnoreCase)
                && string.Equals(source.Repo, queued.Repo, StringComparison.OrdinalIgnoreCase));
        return installed is null
            ? QueueEntryStatus.Queued
            : queued.PublishedAt is { } queuedAt && _comparer.IsNewerRelease(installed, queued.Tag, queuedAt)
            ? QueueEntryStatus.UpdateAvailable
            : QueueEntryStatus.Installed;
    }
}