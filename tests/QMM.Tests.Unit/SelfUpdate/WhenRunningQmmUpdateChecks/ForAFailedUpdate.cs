using Microsoft.Extensions.Logging;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using QMM.App.SelfUpdate.ViewModels;
using QMM.Core.SelfUpdate.Models;
using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.SelfUpdate.WhenRunningQmmUpdateChecks;

/// <summary>
/// The prompt logs a failed "Update now" under its own category, not the workflow's (review PA-D3).
/// </summary>
public sealed class ForAFailedUpdate : WorkflowTestBase
{
    [Test]
    public async Task ThePromptLogsTheErrorUnderItsOwnCategory()
    {
        CheckResult = SelfUpdateCheckResult.Available(Offer);
        Service.UpdateAsync(Arg.Any<SelfUpdateOffer>(), Arg.Any<QmmUpdateChannel>(), Arg.Any<IProgress<int>?>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new IOException("disk full"));
        ClickUpdateNow();

        await Workflow.CheckAsync();

        var entry = PromptLogger.Collector.LatestRecord;
        await Assert.That(entry.Level).IsEqualTo(LogLevel.Error);
        await Assert.That(entry.Category).IsEqualTo(typeof(SelfUpdateDialogViewModel).FullName);
        await Assert.That(entry.Exception).IsTypeOf<IOException>();
    }
}