namespace QMM.Core.GitHub.Models;

/// <summary>
/// How far a download has got.
/// </summary>
/// <param name="Received">The bytes received so far.</param>
/// <param name="Total">The file's size, when GitHub said.</param>
public readonly record struct GitHubDownloadProgress(long Received, long? Total);
