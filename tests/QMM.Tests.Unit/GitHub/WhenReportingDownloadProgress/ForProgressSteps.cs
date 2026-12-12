using QMM.Core.GitHub.Models;
using QMM.Core.GitHub.Services;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.GitHub.WhenReportingDownloadProgress;

public class ForProgressSteps
{
    private const long Megabyte = 1024 * 1024;

    private readonly List<string> _steps = [];

    private GitHubDownloadProgressText Create() => new(new SynchronousProgress<string>(_steps.Add), "o/r v1");

    [Test]
    public async Task WithASize_AStepIsReportedOnlyWhenThePercentageChanges()
    {
        var progress = Create();

        progress.Report(new GitHubDownloadProgress(0, 3 * Megabyte));
        progress.Report(new GitHubDownloadProgress(1000, 3 * Megabyte));
        progress.Report(new GitHubDownloadProgress(Megabyte + 300_000, 3 * Megabyte));
        progress.Report(new GitHubDownloadProgress(Megabyte + 301_000, 3 * Megabyte));

        await Assert.That(_steps).IsEquivalentTo(
            ["Downloading o/r v1: 0 % (0.0 of 3.0 MB)", "Downloading o/r v1: 42 % (1.3 of 3.0 MB)"],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task WithoutASize_AStepIsReportedOnlyWhenTheRoundedSizeChanges()
    {
        var progress = Create();

        progress.Report(new GitHubDownloadProgress(0, null));
        progress.Report(new GitHubDownloadProgress(0, null));
        progress.Report(new GitHubDownloadProgress(1, null));
        progress.Report(new GitHubDownloadProgress(1024, null));
        progress.Report(new GitHubDownloadProgress(1025, null));
        progress.Report(new GitHubDownloadProgress(Megabyte - 1, null));
        progress.Report(new GitHubDownloadProgress(Megabyte, null));
        progress.Report(new GitHubDownloadProgress(Megabyte + 1000, null));
        progress.Report(new GitHubDownloadProgress(Megabyte + 60_000, null));

        await Assert.That(_steps).IsEquivalentTo(
            [
                "Downloading o/r v1",
                "Downloading o/r v1: 1 KB",
                "Downloading o/r v1: 2 KB",
                "Downloading o/r v1: 1024 KB",
                "Downloading o/r v1: 1.0 MB",
                "Downloading o/r v1: 1.1 MB",
            ],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task WithoutAReceiver_NothingIsReported()
    {
        var progress = new GitHubDownloadProgressText(null, "o/r v1");

        progress.Report(new GitHubDownloadProgress(1, null));

        await Assert.That(_steps).IsEmpty();
    }
}