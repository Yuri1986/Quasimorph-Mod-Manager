using System.Globalization;

using QMM.Core.GitHub.Models;
using QMM.Core.Storage.Models;

namespace QMM.Core.GitHub.Services;

/// <summary>
/// Turns byte counts into "Downloading owner/repo tag: 40 % (1.2 of 3.0 MB)" steps, reported only when the percentage
/// changes; without a size from GitHub, "Downloading owner/repo tag: 1.2 MB", reported when that text changes. One per
/// download, created by <see cref="GitHubDownloadProgressFactory" />.
/// </summary>
public sealed class GitHubDownloadProgressText : IProgress<GitHubDownloadProgress>
{
    private readonly IProgress<string>? _progress;
    private readonly string _label;
    private string? _last;

    /// <summary>
    /// Creates the steps for one download.
    /// </summary>
    /// <param name="progress">Where the steps go, or <see langword="null" /> to drop them.</param>
    /// <param name="label">What is downloaded: "owner/repo tag".</param>
    public GitHubDownloadProgressText(IProgress<string>? progress, string label)
    {
        ArgumentNullException.ThrowIfNull(label);
        _progress = progress;
        _label = label;
    }

    /// <inheritdoc />
    public void Report(GitHubDownloadProgress value)
    {
        if (_progress is null)
        {
            return;
        }

        string text;
        if (value.Total is > 0 and var total)
        {
            var percent = Math.Clamp(value.Received * 100 / total, 0, 100);
            text = string.Create(
                CultureInfo.InvariantCulture,
                $"Downloading {_label}: {percent} % ({new ByteSize(total).ToApproximateTextOf(new ByteSize(value.Received))})");
            if (_last is not null && _last.StartsWith(PercentPrefix(percent), StringComparison.Ordinal))
            {
                return;
            }
        }
        else
        {
            text = value.Received > 0
                ? $"Downloading {_label}: {new ByteSize(value.Received).ToApproximateText()}"
                : $"Downloading {_label}";
            if (text == _last)
            {
                return;
            }
        }

        _last = text;
        _progress.Report(text);
    }

    private string PercentPrefix(long percent) =>
        string.Create(CultureInfo.InvariantCulture, $"Downloading {_label}: {percent} % ");
}