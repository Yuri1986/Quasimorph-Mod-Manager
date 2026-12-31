using QMM.Core.Settings.Models;

namespace QMM.Core.SelfUpdate.Abstractions;

/// <summary>
/// Decides which QMM releases an update check may offer (spec "QMM self-update", Update channels; ADR 0013). A
/// release's kind comes from its version: no pre-release label is a stable release, <c>rc</c> a release candidate,
/// <c>dev</c> a developer build. Each channel prefers some kinds and falls back to the others only while none of the
/// preferred kinds is published (maintainer, 2026-12-09): Stable takes stable releases, else release candidates, else
/// developer builds; Release candidates takes stable releases and release candidates, else developer builds; Developer
/// takes every kind.
/// </summary>
public interface IUpdateChannelPolicy
{
    /// <summary>
    /// The tags among <paramref name="tags" /> that a check on <paramref name="channel" /> may offer: those of the first
    /// group of kinds, in the channel's order of preference, that has any. Other pre-release labels and text that isn't
    /// a SemVer version are never eligible. The order of <paramref name="tags" /> is kept.
    /// </summary>
    /// <param name="channel">The "QMM update channel" setting.</param>
    /// <param name="tags">The published releases' versions or tags (a leading <c>v</c> is allowed).</param>
    IReadOnlyList<string> Eligible(QmmUpdateChannel channel, IEnumerable<string> tags);
}