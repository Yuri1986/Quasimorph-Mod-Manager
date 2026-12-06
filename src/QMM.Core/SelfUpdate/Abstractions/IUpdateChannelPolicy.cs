using QMM.Core.Settings.Models;

namespace QMM.Core.SelfUpdate.Abstractions;

/// <summary>
/// Decides which QMM releases an update check may offer (spec "QMM self-update", Update channels; ADR 0013). A
/// release's kind comes from its version: no pre-release label is a stable release, <c>rc</c> a release candidate,
/// <c>dev</c> a developer build.
/// </summary>
public interface IUpdateChannelPolicy
{
    /// <summary>
    /// The channel a check uses: the <paramref name="setting" />, widened to the running copy's own kind, so a release
    /// candidate is offered the next candidate and a developer build the next developer build without changing the
    /// setting. Any other pre-release (a dry-run build) counts as a developer build.
    /// </summary>
    /// <param name="setting">The "QMM update channel" setting.</param>
    /// <param name="runningVersion">The running copy's version.</param>
    QmmUpdateChannel Resolve(QmmUpdateChannel setting, string runningVersion);

    /// <summary>
    /// Whether <paramref name="channel" /> offers a release of <paramref name="version" />: Stable only stable
    /// releases, ReleaseCandidate stable releases and release candidates, Developer stable releases and developer
    /// builds. Other pre-release labels and text that isn't a SemVer version are never offered.
    /// </summary>
    /// <param name="channel">The channel from <see cref="Resolve" />.</param>
    /// <param name="version">A release's version or tag (a leading <c>v</c> is allowed).</param>
    bool Offers(QmmUpdateChannel channel, string version);
}