namespace QMM.App.SelfUpdate.Abstractions;

/// <summary>
/// A Velopack update source that lists only the releases an update channel offers, and tells afterwards whether that
/// listing found none, which Velopack itself reports the same way as "nothing newer" (ADR 0013).
/// </summary>
public interface IChannelReleaseSource
{
    /// <summary>
    /// Whether the last listing found no release that the channel offers. <see langword="false" /> before the first
    /// listing.
    /// </summary>
    bool FoundNoOfferedRelease { get; }
}