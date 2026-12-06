namespace QMM.Core.Settings.Models;

/// <summary>
/// Which QMM releases count as updates (spec "QMM self-update", Update channels; ADR 0013). Each channel is wider than
/// the one before it, so a copy never uses a narrower channel than its own release kind.
/// </summary>
public enum QmmUpdateChannel
{
    /// <summary>
    /// Stable releases (<c>1.2.3</c>) only.
    /// </summary>
    Stable,

    /// <summary>
    /// Stable releases and release candidates (<c>1.2.3-rc.1</c>).
    /// </summary>
    ReleaseCandidate,

    /// <summary>
    /// Stable releases and developer builds (<c>1.2.3-dev.4</c>), never release candidates: SemVer orders
    /// <c>1.2.3-dev.7</c> below <c>1.2.3-rc.1</c> even when it was built later, so a developer copy that took the
    /// candidate would be stuck on it until the stable release.
    /// </summary>
    Developer,
}