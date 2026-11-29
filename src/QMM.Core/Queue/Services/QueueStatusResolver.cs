using QMM.Core.Library.Models;
using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Models;

namespace QMM.Core.Queue.Services;

/// <summary>
/// <see cref="IQueueStatusResolver" /> that matches Workshop entries to folders by Workshop ID (from state or the
/// folder name).
/// </summary>
public sealed class QueueStatusResolver : IQueueStatusResolver
{
    /// <inheritdoc />
    public QueueEntryStatus Resolve(QueueEntry entry, IReadOnlyList<InstalledMod> mods)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(mods);

        return entry.Error is not null
            ? QueueEntryStatus.Failed
            : entry.WorkshopId is not { } id
            || mods.FirstOrDefault(mod => mod.Source is WorkshopModSource workshop && workshop.WorkshopId == id) is not { } installed
            ? QueueEntryStatus.Queued
            : entry.TimeUpdated is { } queued && installed.State?.TimeUpdated is { } baseline && baseline < queued
            ? QueueEntryStatus.UpdateAvailable
            : QueueEntryStatus.Installed;
    }
}