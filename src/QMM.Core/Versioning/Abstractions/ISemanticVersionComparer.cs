namespace QMM.Core.Versioning.Abstractions;

/// <summary>
/// Compares versions by SemVer 2.0 precedence (spec "QMM self-update"): a leading <c>v</c> (a release tag such as
/// <c>v1.2.3</c>) and <c>+build</c> metadata are ignored, and a pre-release is lower than its release.
/// </summary>
public interface ISemanticVersionComparer
{
    /// <summary>
    /// Compares <paramref name="left" /> with <paramref name="right" />.
    /// </summary>
    /// <param name="left">A version or release tag.</param>
    /// <param name="right">A version or release tag.</param>
    /// <param name="result">Below zero when <paramref name="left" /> is lower, zero when equal, above zero when
    /// higher.</param>
    /// <returns><see langword="false" /> when either isn't a SemVer version.</returns>
    bool TryCompare(string left, string right, out int result);

    /// <summary>
    /// Whether <paramref name="version" /> is a SemVer pre-release, for example <c>0.1.0-rc.1</c>.
    /// </summary>
    /// <returns><see langword="false" /> for a release, and for text that isn't a SemVer version.</returns>
    bool IsPreRelease(string version);
}