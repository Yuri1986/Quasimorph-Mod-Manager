using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.App.Dialogs.Services;
using QMM.App.Library.Services;
using QMM.App.Operations.Abstractions;
using QMM.App.Operations.Models;
using QMM.App.Removal.Services;
using QMM.Core.Library.Services;
using QMM.Core.Operations.Models;
using QMM.Core.Operations.Services;
using QMM.Core.Removal.Abstractions;
using QMM.Core.Removal.Models;
using QMM.Core.Trash.Models;
using QMM.Tests.Common.Dialogs.Services;

namespace QMM.Tests.Unit.Removal;

/// <summary>
/// The Remove workflow over a guard that lets it run, recorded dialogs and a substitute remover.
/// </summary>
public abstract class RemovalWorkflowTestBase
{
    protected RemovalWorkflowTestBase()
    {
        Guard.EnsureAsync(Operation.Remove, Arg.Any<CancellationToken>()).Returns(GuardDecision.Proceed);
    }

    protected IOperationGuard Guard { get; } = Substitute.For<IOperationGuard>();

    protected IModRemover Remover { get; } = Substitute.For<IModRemover>();

    protected RecordingDialogService Dialogs { get; } = new();

    protected OperationTracker Tracker { get; } = new();

    protected ModRemovalWorkflow Workflow() =>
        new(Guard, Dialogs, Tracker, Remover, new ModLabelFormatter(new ModSourceDetector()), new ShortListFormatter(), NullLogger<ModRemovalWorkflow>.Instance);

    /// <summary>
    /// The remover's result for <paramref name="folder" />, moved to <paramref name="destination" /> (into
    /// <c>fallback/&lt;folder&gt;</c> when that is the fallback folder).
    /// </summary>
    protected static ModRemovalResult Removed(string folder, string uniqueModName, TrashDestination destination) => new(
        folder,
        uniqueModName,
        new TrashResult(destination, destination == TrashDestination.FallbackFolder ? "fallback/" + folder : null, [], null),
        true,
        []);
}