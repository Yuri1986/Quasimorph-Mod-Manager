using Microsoft.Extensions.Logging.Abstractions;

using QMM.App.Dialogs.Models;
using QMM.App.Library.Models;
using QMM.App.Library.Services;
using QMM.App.Operations.Models;
using QMM.Core.Library.Models;
using QMM.Core.LoadOrder.Services;
using QMM.Core.Operations.Models;
using QMM.Core.Operations.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Library.WhenCleaningUpModList;

/// <summary>
/// The Clean up workflow on its own: it refuses with unsaved edits, passes the guard, shows the fresh library, and
/// returns what to report (errors included, instead of throwing) without showing a dialog while it runs.
/// </summary>
public class ForWorkflow
{
    private readonly MainWindowViewModelBuilder _builder = new();
    private readonly LibraryFixture _fixture = new();
    private readonly List<LibrarySnapshot> _shown = [];

    private readonly OperationTracker _tracker = new();

    private ModListCleanUpWorkflow CreateWorkflow() =>
        new(
            _builder.LibraryLoader,
            new LoadOrderService(_builder.ModPrefs, new LoadOrderEditor(), NullLogger<LoadOrderService>.Instance),
            _builder.Guard,
            _tracker,
            _builder.Dialogs,
            NullLogger<ModListCleanUpWorkflow>.Instance);

    private void UseStaleEntries() => _builder.UseLibrary(LibraryFixture.Snapshot(
        [_fixture.Mod("A", "A"), _fixture.Mod("B", "B")],
        new ModLoadOrder(["A", "Gone", "B"], ["Old"])));

    [Test]
    public async Task UnsavedEdits_SayToSaveFirst_WithoutAskingTheGuard()
    {
        var canStart = await CreateWorkflow().CanStartAsync(hasUnsavedChanges: true);

        await Assert.That(canStart).IsFalse();
        await Assert.That(_builder.Guard.Requests).IsEmpty();
        await Assert.That(_builder.Dialogs.Shown.Single().Message).StartsWith("Apply or discard your changes");
    }

    [Test]
    public async Task WithoutEdits_TheGuardDecides()
    {
        var workflow = CreateWorkflow();

        var proceeds = await workflow.CanStartAsync(hasUnsavedChanges: false);
        _builder.Guard.Decision = GuardDecision.Refused;
        var refused = await workflow.CanStartAsync(hasUnsavedChanges: false);

        await Assert.That(proceeds).IsTrue();
        await Assert.That(refused).IsFalse();
        await Assert.That(_builder.Guard.Requests).IsEquivalentTo([Operation.CleanUpModList, Operation.CleanUpModList]);
    }

    [Test]
    public async Task TheCleanedLoadOrder_IsShown_AndTheReportIsLeftToTheCaller()
    {
        UseStaleEntries();
        var workflow = CreateWorkflow();

        var report = await workflow.CleanUpAsync(_shown.Add);

        await Assert.That(_builder.Dialogs.Shown).IsEmpty();
        await Assert.That(_tracker.IsBusy).IsFalse();
        await Assert.That(_shown.Single().LoadOrder!.Order).IsEquivalentTo(["A", "B"]);
        await Assert.That(_builder.ModPrefs.Current!.Order).IsEquivalentTo(["A", "B"]);
        await Assert.That(report).IsEqualTo(new ModListCleanUpReport(false, "Removed 2 entries for mods that aren't installed: Gone, Old."));

        await workflow.ShowReportAsync(report!);

        var dialog = _builder.Dialogs.Shown.Single();
        await Assert.That(dialog.Kind).IsEqualTo(DialogKind.Information);
        await Assert.That(dialog.Title).IsEqualTo("Clean up mod list");
        await Assert.That(dialog.Message).IsEqualTo("Removed 2 entries for mods that aren't installed: Gone, Old.");
    }

    [Test]
    public async Task AnEmptyScan_IsShown_ButRemovesNothing()
    {
        UseStaleEntries();
        _builder.LibraryLoader.Snapshot = LibrarySnapshot.Empty;

        var report = await CreateWorkflow().CleanUpAsync(_shown.Add);

        await Assert.That(_shown.Single().Mods).IsEmpty();
        await Assert.That(_builder.ModPrefs.WriteCount).IsEqualTo(0);
        await Assert.That(report!.IsError).IsTrue();
        await Assert.That(_builder.Dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task AFailedScan_IsReportedAsAnError()
    {
        _builder.LibraryLoader.Failure = new IOException("disk gone");
        var workflow = CreateWorkflow();

        var report = await workflow.CleanUpAsync(_shown.Add);
        await workflow.ShowReportAsync(report!);

        await Assert.That(_shown).IsEmpty();
        var dialog = _builder.Dialogs.Shown.Single();
        await Assert.That(dialog.Kind).IsEqualTo(DialogKind.Error);
        await Assert.That(dialog.Title).IsEqualTo("Can't clean up the mod list");
        await Assert.That(dialog.Message).IsEqualTo("disk gone");
    }
}