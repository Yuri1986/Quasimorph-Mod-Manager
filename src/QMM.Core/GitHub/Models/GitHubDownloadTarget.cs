namespace QMM.Core.GitHub.Models;

/// <summary>
/// The file of a release that will be installed.
/// </summary>
/// <param name="FileName">The file name to save it as (its extension picks the extractor).</param>
/// <param name="Url">Where to download it.</param>
/// <param name="AssetChoice">The choice remembered for updates: the asset's pattern, or the source archive.</param>
public sealed record GitHubDownloadTarget(string FileName, Uri Url, GitHubAssetChoice AssetChoice);