namespace QMM.Core.ModUpdates.Models;

/// <summary>
/// The newest version of a mod's source, as the last update check found it.
/// </summary>
/// <param name="Kind">Whether the item or release exists.</param>
/// <param name="UpdatedAt">The Workshop item's <c>time_updated</c>, or the release's <c>published_at</c> (UTC).</param>
/// <param name="Tag">For GitHub: the release's tag.</param>
/// <param name="ChangeNotesUrl">The Workshop change notes, or the GitHub release page.</param>
/// <param name="BanReason">For <see cref="RemoteModVersionKind.Banned" />: Steam's reason, if it sent one.</param>
public sealed record RemoteModVersion(
    RemoteModVersionKind Kind,
    DateTimeOffset? UpdatedAt = null,
    string? Tag = null,
    Uri? ChangeNotesUrl = null,
    string? BanReason = null)
{
    /// <summary>
    /// A Workshop item that no longer exists.
    /// </summary>
    public static readonly RemoteModVersion RemovedFromWorkshop = new(RemoteModVersionKind.RemovedFromWorkshop);

    /// <summary>
    /// A repository without a usable release.
    /// </summary>
    public static readonly RemoteModVersion ReleaseMissing = new(RemoteModVersionKind.ReleaseMissing);
}