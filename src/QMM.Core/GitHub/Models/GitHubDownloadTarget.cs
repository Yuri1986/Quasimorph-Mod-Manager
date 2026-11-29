namespace QMM.Core.GitHub.Models;

/// <summary>
/// The file of a release that will be installed.
/// </summary>
/// <param name="FileName">The file name to save it as (its extension picks the extractor).</param>
/// <param name="Url">Where to download it.</param>
/// <param name="AssetPattern">The pattern remembered for updates (<c>GitHubAssetSelector.ZipballPattern</c> for the
/// source archive).</param>
/// <param name="IsZipball">Whether it is the repository's source archive.</param>
public sealed record GitHubDownloadTarget(string FileName, Uri Url, string AssetPattern, bool IsZipball);
