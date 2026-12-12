using System.Globalization;
using System.Text.Json.Serialization;

using QMM.Core.ModLists.Models;
using QMM.Core.ModUpdates.Models;

namespace QMM.Core.Library.Models;

/// <summary>
/// A Steam Workshop item; updatable through the Steam Web API.
/// </summary>
/// <param name="WorkshopId">The Workshop ID.</param>
/// <param name="Pinned">Whether the user pinned the installed copy: update checks still read the item (a ban or a newer
/// version shows), but no update, sync or queue download replaces the copy until it is unpinned.</param>
public sealed record WorkshopModSource(ulong WorkshopId, bool Pinned = false) : ModSource
{
    /// <inheritdoc />
    public override bool IsUpdatable => true;

    /// <inheritdoc />
    [JsonIgnore]
    public override bool IsPinned => Pinned;

    /// <summary>
    /// Identifies the item in the download queue and in update progress: <c>workshop:&lt;id&gt;</c>.
    /// </summary>
    [JsonIgnore]
    public string Key => string.Create(CultureInfo.InvariantCulture, $"workshop:{WorkshopId}");

    /// <inheritdoc />
    public override ModSource AsPinned() => this with { Pinned = true };

    /// <inheritdoc />
    public override ModSource AsUnpinned() => this with { Pinned = false };

    /// <summary>
    /// The remote version is newer when its <c>time_updated</c> is later than the baseline recorded in
    /// <paramref name="state" />; with an unknown baseline it never is.
    /// </summary>
    public override bool IsUpdatedBy(RemoteModVersion remote, ModStateEntry? state)
    {
        ArgumentNullException.ThrowIfNull(remote);
        return remote.UpdatedAt is { } updatedAt && state?.TimeUpdated is { } baseline && updatedAt > baseline;
    }

    /// <inheritdoc />
    public override ModListEntry ToListEntry(string uniqueModName, string? title) => new(uniqueModName, title, WorkshopId: WorkshopId);
}