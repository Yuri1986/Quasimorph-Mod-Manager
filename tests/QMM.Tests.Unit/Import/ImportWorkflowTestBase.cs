using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.App.Dialogs.Services;
using QMM.App.Import.Abstractions;
using QMM.App.Import.Services;
using QMM.Core.Operations.Services;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Import.Services;
using QMM.Tests.Common.Operations.Services;
using QMM.Tests.Unit.Installation;

namespace QMM.Tests.Unit.Import;

/// <summary>
/// The import workflow over the real preparer and install pipeline on an in-memory file system, with a scripted guard,
/// a trust notice that agrees unless a test says otherwise, and recorded dialogs.
/// </summary>
public abstract class ImportWorkflowTestBase : InstallTestBase
{
    protected ImportWorkflowTestBase()
    {
        Import = new ImportFixture(FileSystem, FileSystem.Path.Combine(FileSystem.Path.GetTempPath(), "qmm-install"));
        TrustNotice.AcknowledgeAsync(Arg.Any<CancellationToken>()).Returns(true);
        Workflow = new ModImportWorkflow(
            Guard,
            TrustNotice,
            Tracker,
            Import.Preparer,
            new DialogModRootSelector(Dialogs),
            Pipeline.Installer,
            Import.Staging,
            new ImportOutcomeReporter(Dialogs, new BatchResultReporter(Dialogs)),
            NullLogger<ModImportWorkflow>.Instance);
    }

    protected ImportFixture Import { get; }

    protected ScriptedOperationGuard Guard { get; } = new();

    protected ITrustNotice TrustNotice { get; } = Substitute.For<ITrustNotice>();

    protected RecordingDialogService Dialogs { get; } = new();

    protected OperationTracker Tracker { get; } = new();

    protected ModImportWorkflow Workflow { get; }
}