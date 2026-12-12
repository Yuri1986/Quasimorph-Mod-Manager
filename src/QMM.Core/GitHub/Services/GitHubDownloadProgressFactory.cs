using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;

namespace QMM.Core.GitHub.Services;

/// <summary>
/// <see cref="IGitHubDownloadProgressFactory" />: a new <see cref="GitHubDownloadProgressText" /> per download, because
/// each one remembers what it reported last.
/// </summary>
public sealed class GitHubDownloadProgressFactory : IGitHubDownloadProgressFactory
{
    /// <inheritdoc />
    public IProgress<GitHubDownloadProgress> Create(IProgress<string>? progress, string label) =>
        new GitHubDownloadProgressText(progress, label);
}