using Microsoft.Extensions.Logging.Abstractions;

using QMM.App.Dialogs.Models;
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
/// The Clean up workflow on its own: it refuses with unsaved edits, passes the guard, shows the fresh library before
/// it reports, and shows errors instead of throwing.
/// </summary>
public class ForWorkflow
{
    private readonly MainWindowViewModelBuilder _builder = new();
    private readonly LibraryFixture _fixture = new();
    private readonly List<LibrarySnapshot> _shown = [];

    private ModListCleanUpWorkflow CreateWorkflow() =>
        new(
            _builder.LibraryLoader,
            new LoadOrderService(_builder.ModPrefs, new LoadOrderEditor(), NullLogger<LoadOrderService>.Instance),
            _builder.Guard,
            new OperationTracker(),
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
        await Assert.That(_builder.Dialogs.Shown.Single().Message).StartsWith("Save or restore your changes");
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
    public async Task TheCleanedLoadOrder_IsShownBeforeTheReport()
    {
        UseStaleEntries();
        var dialogsWhenShown = -1;

        await CreateWorkflow().CleanUpAsync(snapshot =>
        {
            _shown.Add(snapshot);
            dialogsWhenShown = _builder.Dialogs.Shown.Count;
        });

        await Assert.That(dialogsWhenShown).IsEqualTo(0);
        await Assert.That(_shown.Single().LoadOrder!.Order).IsEquivalentTo(["A", "B"]);
        await Assert.That(_builder.ModPrefs.Current!.Order).IsEquivalentTo(["A", "B"]);
        await Assert.That(_builder.Dialogs.Shown.Single().Message)
            .IsEqualTo("Removed 2 entries for mods that aren't installed: Gone, Old.");
    }

    [Test]
    public async Task AnEmptyScan_IsShown_ButRemovesNothing()
    {
        UseStaleEntries();
        _builder.LibraryLoader.Snapshot = LibrarySnapshot.Empty;

        await CreateWorkflow().CleanUpAsync(_shown.Add);

        await Assert.That(_shown.Single().Mods).IsEmpty();
        await Assert.That(_builder.ModPrefs.WriteCount).IsEqualTo(0);
        await Assert.That(_builder.Dialogs.Shown.Single().Kind).IsEqualTo(DialogKind.Error);
    }

    [Test]
    public async Task AFailedScan_IsShownAsAnError()
    {
        _builder.LibraryLoader.Failure = new IOException("disk gone");

        await CreateWorkflow().CleanUpAsync(_shown.Add);

        await Assert.That(_shown).IsEmpty();
        var dialog = _builder.Dialogs.Shown.Single();
        await Assert.That(dialog.Kind).IsEqualTo(DialogKind.Error);
        await Assert.That(dialog.Title).IsEqualTo("Can't clean up the mod list");
        await Assert.That(dialog.Message).IsEqualTo("disk gone");
    }
}