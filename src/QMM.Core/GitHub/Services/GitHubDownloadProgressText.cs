using System.Globalization;

using QMM.Core.GitHub.Models;
using QMM.Core.Storage.Models;

namespace QMM.Core.GitHub.Services;

/// <summary>
/// Turns byte counts into "Downloading owner/repo tag: 40 % (1.2 of 3.0 MB)" steps, reported only when the percentage
/// changes; without a size from GitHub, "Downloading owner/repo tag: 1.2 MB", reported when the rounded size changes.
/// Whether something changed is decided on the numbers of the last reported step, before any text is made. One per
/// download, created by <see cref="GitHubDownloadProgressFactory" />.
/// </summary>
public sealed class GitHubDownloadProgressText : IProgress<GitHubDownloadProgress>
{
    private readonly IProgress<string>? _progress;
    private readonly string _label;
    private GitHubDownloadProgress? _last;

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

        if (_last is { } last && IsSameStep(last, value))
        {
            return;
        }

        _last = value;
        _progress.Report(value.Total is > 0 and var total
            ? string.Create(
                CultureInfo.InvariantCulture,
                $"Downloading {_label}: {Percent(value.Received, total)} % ({new ByteSize(total).ToApproximateTextOf(new ByteSize(value.Received))})")
            : value.Received > 0
            ? $"Downloading {_label}: {new ByteSize(value.Received).ToApproximateText()}"
            : $"Downloading {_label}");
    }

    // Whether the step for value would say what the step for last said: the same percentage, or (without a size) the
    // same rounded size.
    private static bool IsSameStep(GitHubDownloadProgress last, GitHubDownloadProgress value) =>
        value.Total is > 0 and var total
            ? last.Total is > 0 and var lastTotal && Percent(last.Received, lastTotal) == Percent(value.Received, total)
            : last.Total is not > 0
            && (last.Received > 0) == (value.Received > 0)
            && (value.Received <= 0 || new ByteSize(value.Received).HasSameApproximateText(new ByteSize(last.Received)));

    private static long Percent(long received, long total) => Math.Clamp(received * 100 / total, 0, 100);
}