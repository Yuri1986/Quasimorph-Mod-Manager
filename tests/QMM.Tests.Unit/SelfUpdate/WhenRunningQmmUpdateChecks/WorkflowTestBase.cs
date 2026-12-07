using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.App.SelfUpdate.Services;
using QMM.App.SelfUpdate.ViewModels;
using QMM.App.Shell.Services;
using QMM.App.Threading.Services;
using QMM.Core.Operations.Services;
using QMM.Core.SelfUpdate.Abstractions;
using QMM.Core.SelfUpdate.Models;
using QMM.Core.SelfUpdate.Services;
using QMM.Core.Settings.Models;
using QMM.Core.Versioning.Services;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Lifetime.Services;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.Threading.Services;
using QMM.Tests.Common.Versioning.Services;

namespace QMM.Tests.Unit.SelfUpdate.WhenRunningQmmUpdateChecks;

/// <summary>
/// The real workflow over a substitute service, recording dialogs, real status notes and a recording lifetime.
/// </summary>
public abstract class WorkflowTestBase
{
    protected static readonly SelfUpdateOffer Offer = new(
        "0.1.0",
        "0.1.1",
        "Fixes.",
        new Uri("https://github.com/Yuri1986/Quasimorph-Mod-Manager/releases/tag/v0.1.1"),
        UpdatesInPlace: true);

    protected WorkflowTestBase()
    {
        Notes = new StatusNotes(new ImmediateUiDispatcher());
        Service.CheckAsync(Arg.Any<QmmUpdateChannel>(), Arg.Any<CancellationToken>())
            .Returns(_ => CheckResult);
        Service.UpdateAsync(Arg.Any<SelfUpdateOffer>(), Arg.Any<QmmUpdateChannel>(), Arg.Any<IProgress<int>?>(), Arg.Any<CancellationToken>())
            .Returns(_ => Outcome);
    }

    protected ISelfUpdateService Service { get; } = Substitute.For<ISelfUpdateService>();

    protected OperationTracker Tracker { get; } = new();

    protected RecordingDialogService Dialogs { get; } = new();

    protected StatusNotes Notes { get; }

    protected RecordingLifetime Lifetime { get; } = new();

    protected FakeSettingsMonitor Settings { get; } = new();

    /// <summary>
    /// The running version, read when <see cref="Workflow" /> is first used; a release unless a test changes it.
    /// </summary>
    protected string RunningVersion { get; set; } = "0.1.0";

    protected SelfUpdateWorkflow Workflow => field ??= new SelfUpdateWorkflow(
                Service,
                Tracker,
                Dialogs,
                Notes,
                Lifetime,
                new ImmediateUiDispatcher(),
                Settings,
                new FixedVersionProvider(RunningVersion),
                new UpdateChannelPolicy(new SemanticVersionComparer()),
                new ExclusiveGate(),
                NullLogger<SelfUpdateWorkflow>.Instance);


    protected SelfUpdateCheckResult CheckResult { get; set; } = SelfUpdateCheckResult.UpToDate("0.1.0");

    protected SelfUpdateOutcome Outcome { get; set; } = SelfUpdateOutcome.Restarting;

    /// <summary>
    /// Answers the next prompt with "Update now" (run to the end) and returns what the dialog closed with.
    /// </summary>
    protected void ClickUpdateNow() =>
        Dialogs.AnswerDialog<SelfUpdateDialogViewModel>(prompt =>
        {
            prompt.UpdateNowCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            return prompt.Result;
        });
}