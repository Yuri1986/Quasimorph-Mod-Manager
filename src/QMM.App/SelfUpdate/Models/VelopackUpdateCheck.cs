using Velopack;

namespace QMM.App.SelfUpdate.Models;

/// <summary>
/// The answer of Velopack's release feed: the update it offers, if any, and whether the update channel had no release
/// at all.
/// </summary>
/// <param name="Update">The update, or <see langword="null" /> when nothing newer is offered.</param>
/// <param name="IsChannelEmpty">Whether the channel has no release yet (then <paramref name="Update" /> is null).</param>
public sealed record VelopackUpdateCheck(UpdateInfo? Update, bool IsChannelEmpty)
{
    /// <summary>
    /// The channel has no release yet.
    /// </summary>
    public static VelopackUpdateCheck ChannelEmpty { get; } = new(null, IsChannelEmpty: true);

    /// <summary>
    /// The channel has releases; <paramref name="update" /> is the newer one, or <see langword="null" /> when none is newer.
    /// </summary>
    public static VelopackUpdateCheck Of(UpdateInfo? update) => new(update, IsChannelEmpty: false);
}