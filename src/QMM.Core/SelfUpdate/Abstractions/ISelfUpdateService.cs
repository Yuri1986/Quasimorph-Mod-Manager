using QMM.Core.SelfUpdate.Models;
using QMM.Core.Settings.Models;

namespace QMM.Core.SelfUpdate.Abstractions;

/// <summary>
/// QMM's own update (spec "QMM self-update"). The composition root picks the implementation by install kind: Velopack
/// installs update in place, other copies are told about the new version and get its release page.
/// </summary>
public interface ISelfUpdateService
{
    /// <summary>
    /// Looks for a version newer than the running one on GitHub Releases. Network problems, rate limits and unreadable
    /// answers are a failed result, not an exception.
    /// </summary>
    /// <param name="channel">Which releases count as updates: the "QMM update channel" setting, widened to the running
    /// copy's own kind (<see cref="IUpdateChannelPolicy.Resolve" />).</param>
    /// <param name="cancellationToken">Cancels the check.</param>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<SelfUpdateCheckResult> CheckAsync(QmmUpdateChannel channel, CancellationToken cancellationToken = default);

    /// <summary>
    /// Does what "Update now" means for this install kind: downloads <paramref name="offer" /> and arranges for it to
    /// be applied when QMM exits (<see cref="SelfUpdateOutcome.Restarting" />), or opens its release page
    /// (<see cref="SelfUpdateOutcome.ReleasePageOpened" />).
    /// </summary>
    /// <param name="offer">The offer from <see cref="CheckAsync" />.</param>
    /// <param name="channel">The same channel as for the check.</param>
    /// <param name="progress">Receives the download's progress in percent, when there is a download.</param>
    /// <param name="cancellationToken">Cancels the download; nothing is applied then.</param>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    /// <exception cref="Exception">The download or the browser failed; the message is meant for the user.</exception>
    Task<SelfUpdateOutcome> UpdateAsync(
        SelfUpdateOffer offer,
        QmmUpdateChannel channel,
        IProgress<int>? progress,
        CancellationToken cancellationToken = default);
}