using System.Diagnostics.CodeAnalysis;

namespace QMM.Core.SelfUpdate.Models;

/// <summary>
/// The answer of a QMM update check: an offer, nothing newer, no release on the channel yet, or why the check failed.
/// </summary>
/// <param name="CurrentVersion">The running version.</param>
/// <param name="Status">What the check found.</param>
/// <param name="Offer">The newer version, when there is one.</param>
/// <param name="Error">Why the check failed (a sentence for the user), when it did.</param>
public sealed record SelfUpdateCheckResult(string CurrentVersion, SelfUpdateCheckStatus Status, SelfUpdateOffer? Offer, string? Error)
{
    /// <summary>
    /// Whether the check failed.
    /// </summary>
    [MemberNotNullWhen(true, nameof(Error))]
    public bool IsFailed => Error is not null;

    /// <summary>
    /// A newer version exists.
    /// </summary>
    public static SelfUpdateCheckResult Available(SelfUpdateOffer offer)
    {
        ArgumentNullException.ThrowIfNull(offer);
        return new(offer.CurrentVersion, SelfUpdateCheckStatus.UpdateAvailable, offer, null);
    }

    /// <summary>
    /// The channel has releases, and none is newer.
    /// </summary>
    public static SelfUpdateCheckResult UpToDate(string currentVersion) =>
        new(currentVersion, SelfUpdateCheckStatus.UpToDate, null, null);

    /// <summary>
    /// No release is published on the channel yet.
    /// </summary>
    public static SelfUpdateCheckResult NoReleaseOnChannel(string currentVersion) =>
        new(currentVersion, SelfUpdateCheckStatus.NoReleaseOnChannel, null, null);

    /// <summary>
    /// The check failed.
    /// </summary>
    public static SelfUpdateCheckResult Failed(string currentVersion, string error) =>
        new(currentVersion, SelfUpdateCheckStatus.Failed, null, error);
}