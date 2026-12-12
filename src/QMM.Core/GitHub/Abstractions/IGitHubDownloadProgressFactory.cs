using QMM.Core.GitHub.Models;

namespace QMM.Core.GitHub.Abstractions;

/// <summary>
/// Creates the progress text of one GitHub download.
/// </summary>
public interface IGitHubDownloadProgressFactory
{
    /// <summary>
    /// A new progress for one download of <paramref name="label" /> ("owner/repo tag"), which reports its steps as text
    /// to <paramref name="progress" />.
    /// </summary>
    IProgress<GitHubDownloadProgress> Create(IProgress<string>? progress, string label);
}