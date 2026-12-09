namespace QMM.Core.Settings.Models;

/// <summary>
/// Which QMM releases count as updates (spec "QMM self-update", Update channels; ADR 0013). A channel falls back to
/// other kinds only while none of the kinds it prefers is published (<c>IUpdateChannelPolicy</c>).
/// </summary>
public enum QmmUpdateChannel
{
    /// <summary>
    /// The newest stable release (<c>1.2.3</c>); without any, the newest release candidate; without any, the newest
    /// developer build.
    /// </summary>
    Stable,

    /// <summary>
    /// The newest stable release or release candidate (<c>1.2.3-rc.1</c>); without any, the newest developer build.
    /// </summary>
    ReleaseCandidate,

    /// <summary>
    /// The newest release of any kind: stable, release candidate or developer build (<c>1.2.3-dev.4</c>).
    /// </summary>
    Developer,
}