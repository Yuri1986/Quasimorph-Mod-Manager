namespace QMM.Core.Installation.Models;

/// <summary>
/// The suffixes of the safe swap's folders next to a mod folder (spec Rule 2).
/// </summary>
public static class SwapSuffixes
{
    /// <summary>
    /// The new version's copy, before it is renamed into place.
    /// </summary>
    public const string Copy = ".qmm-tmp";

    /// <summary>
    /// The previous version, after it was renamed away.
    /// </summary>
    public const string OldVersion = ".qmm-old";
}