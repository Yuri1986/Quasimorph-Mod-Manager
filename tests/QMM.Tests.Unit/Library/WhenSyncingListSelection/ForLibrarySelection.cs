using NSubstitute;

using QMM.App.Library.Abstractions;
using QMM.App.Library.Models;
using QMM.App.Library.Services;
using QMM.App.Library.ViewModels;
using QMM.Core.Library.Models;
using QMM.Tests.Common.Library.Services;

using TUnit.Assertions.Enums;

namespace QMM.Tests.Unit.Library.WhenSyncingListSelection;

/// <summary>
/// <see cref="LibrarySelection" />: selecting in one list clears the other and names the row the details panel shows;
/// the targets of », « and Remove; the selection kept across a rescan.
/// </summary>
public class ForLibrarySelection
{
    private readonly LibraryFixture _fixture = new();
    private readonly ModListViewModel _inactive = new("No inactive mods.");
    private readonly ModListViewModel _active = new("No active mods.");
    private readonly List<ModRowViewModel> _chosen = [];
    private readonly List<EventArgs> _changes = [];

    [Test]
    public async Task SelectingInOneList_ClearsTheOther_AndChoosesTheLastSelectedRow()
    {
        var (a, b, c) = (Row("A", active: false), Row("B", active: false), Row("C", active: true));
        using var selection = Build([a, b], [c]);
        _active.Select([c]);
        _chosen.Clear();

        _inactive.Select([a, b]);

        await Assert.That(_active.SelectedRows).IsEmpty();
        // Select adds the rows one by one, so each is chosen in turn; the last one stays shown.
        await Assert.That(_chosen[^1]).IsSameReferenceAs(b);
        await Assert.That(_changes).IsNotEmpty();
    }

    [Test]
    public async Task ClearingAList_ChoosesNothing()
    {
        var a = Row("A", active: false);
        using var selection = Build([a], []);
        _inactive.Select([a]);
        _chosen.Clear();

        _inactive.SelectedRows.Clear();

        await Assert.That(_chosen).IsEmpty();
    }

    [Test]
    public async Task SelectAlone_SelectsTheRowInItsList_AndClearsTheOther()
    {
        var (a, c) = (Row("A", active: false), Row("C", active: true));
        using var selection = Build([a], [c]);
        _inactive.Select([a]);

        selection.SelectAlone(c);

        await Assert.That(_inactive.SelectedRows).IsEmpty();
        await Assert.That(_active.SelectedRows).IsEquivalentTo([c]);
        await Assert.That(_chosen[^1]).IsSameReferenceAs(c);
    }

    [Test]
    public async Task Targets_AreTheSelectedRowsThatCanBeActive_InListOrder()
    {
        var (a, b, none) = (Row("A", active: false), Row("B", active: false), WithoutManifest("None"));
        using var selection = Build([a, b, none], []);
        _inactive.Select([none, b, a]);

        await Assert.That(selection.Targets(active: false, b)).IsEquivalentTo([a, b], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Targets_FallBackToTheShownMod_OnlyWhenItIsInThatList()
    {
        var (a, c) = (Row("A", active: false), Row("C", active: true));
        using var selection = Build([a], [c]);

        await Assert.That(selection.Targets(active: false, a)).IsEquivalentTo([a]);
        await Assert.That(selection.Targets(active: true, a)).IsEmpty();
        await Assert.That(selection.Targets(active: true, c)).IsEquivalentTo([c]);
        await Assert.That(selection.Targets(active: false, null)).IsEmpty();
    }

    [Test]
    public async Task RowsToRemove_AreTheSelectedRowsOfOneList_OrElseTheShownMod()
    {
        var (a, b, c) = (Row("A", active: false), Row("B", active: false), Row("C", active: true));
        using var selection = Build([a, b], [c]);

        await Assert.That(selection.RowsToRemove(null)).IsEmpty();
        await Assert.That(selection.RowsToRemove(c)).IsEquivalentTo([c]);
        _inactive.Select([b, a]);
        await Assert.That(selection.RowsToRemove(c)).IsEquivalentTo([a, b], CollectionOrdering.Matching);
        _active.Select([c]);
        await Assert.That(selection.RowsToRemove(a)).IsEquivalentTo([c]);
    }

    [Test]
    public async Task CaptureAndRestore_SelectTheNewRowsOfTheSameFolders()
    {
        var (a, b, c) = (Row("A", active: false), Row("B", active: false), Row("C", active: true));
        using var selection = Build([a, b], [c]);
        _inactive.Select([b]);
        var snapshot = selection.Capture(b);
        await Assert.That(snapshot.SelectedFolder).IsEqualTo("B");

        var (newA, newB, newC) = (Row("A", active: false), Row("B", active: false), Row("C", active: true));
        _inactive.SetRows([newA, newB]);
        _active.SetRows([newC]);
        var shown = selection.Restore([newA, newB, newC], snapshot);

        await Assert.That(shown).IsSameReferenceAs(newB);
        await Assert.That(_inactive.SelectedRows).IsEquivalentTo([newB]);
        await Assert.That(_active.SelectedRows).IsEmpty();
    }

    [Test]
    public async Task Restore_WithoutTheShownFolder_ReturnsNull()
    {
        using var selection = Build([], []);

        var shown = selection.Restore(
            [Row("A", active: false)],
            new LibrarySelectionSnapshot("Gone", new HashSet<string>(), new HashSet<string>()));

        await Assert.That(shown).IsNull();
    }

    [Test]
    public async Task Clear_EmptiesBothLists_WithoutChoosingARow()
    {
        var (a, c) = (Row("A", active: false), Row("C", active: true));
        using var selection = Build([a], [c]);
        _inactive.Select([a]);
        _chosen.Clear();

        selection.Clear();

        await Assert.That(_inactive.Rows).IsEmpty();
        await Assert.That(_active.Rows).IsEmpty();
        await Assert.That(_inactive.SelectedRows).IsEmpty();
        await Assert.That(_chosen).IsEmpty();
    }

    [Test]
    public async Task AfterDispose_ListChangesAreNotFollowed()
    {
        var a = Row("A", active: false);
        var selection = Build([a], []);
        selection.Dispose();
        _changes.Clear();

        _inactive.Select([a]);

        await Assert.That(_chosen).IsEmpty();
        await Assert.That(_changes).IsEmpty();
    }

    [Test]
    public async Task TheFactory_CreatesASelectionOverTheGivenLists()
    {
        var a = Row("A", active: false);
        _inactive.SetRows([a]);
        using var selection = new LibrarySelectionFactory().Create(_inactive, _active);
        ModRowViewModel? chosen = null;
        selection.RowChosen += (_, row) => chosen = row;

        _inactive.Select([a]);

        await Assert.That(chosen).IsSameReferenceAs(a);
    }

    private LibrarySelection Build(IReadOnlyList<ModRowViewModel> inactive, IReadOnlyList<ModRowViewModel> active)
    {
        _inactive.SetRows(inactive);
        _active.SetRows(active);
        var selection = new LibrarySelection(_inactive, _active);
        selection.RowChosen += (_, row) => _chosen.Add(row);
        selection.SelectionChanged += (_, e) => _changes.Add(e);
        return selection;
    }

    private ModRowViewModel Row(string folder, bool active)
    {
        var row = new ModRowViewModel(_fixture.Mod(folder, folder), folder, "Source", Substitute.For<IModRowActions>());
        row.SetLoadState(active, active ? 1 : null, ModStatus.UpToDate, string.Empty, string.Empty);
        return row;
    }

    private ModRowViewModel WithoutManifest(string folder) =>
        new(_fixture.WithoutManifest(folder), folder, "Source", Substitute.For<IModRowActions>());
}