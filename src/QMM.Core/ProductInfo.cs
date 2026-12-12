namespace QMM.Core;

/// <summary>
/// Build-time constants that identify the product.
/// </summary>
public static class ProductInfo
{
    /// <summary>
    /// The short product name.
    /// </summary>
    public const string Name = "QMM";

    /// <summary>
    /// The display name used for window titles.
    /// </summary>
    public const string DisplayName = "Quasimorph Mod Manager";

    /// <summary>
    /// The owner of the GitHub repository that QMM checks for its own updates.
    /// </summary>
    public const string UpdateRepositoryOwner = "Yuri1986";

    /// <summary>
    /// The name of the GitHub repository that QMM checks for its own updates.
    /// </summary>
    public const string UpdateRepositoryName = "Quasimorph-Mod-Manager";

    /// <summary>
    /// The GitHub repository that QMM checks for its own updates (owner/repo).
    /// </summary>
    public const string UpdateRepository = UpdateRepositoryOwner + "/" + UpdateRepositoryName;

    /// <summary>
    /// What comes before the version in the tag of a QMM release: <c>v1.2.3</c>.
    /// </summary>
    public const string ReleaseTagPrefix = "v";
}