using QMM.Core.Operations.Models;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Library.WhenRefreshingLibrary;

/// <summary>
/// Spec acceptance tests 1 (listing, Inactive and Active lists) and 6 (the duplicate warning on both rows).
/// </summary>
public class ForValidSetup
{
    private readonly MainWindowViewModelBuilder _builder = new();

    [Test]
    public async Task EveryModIsListedWithItsSourceStatusAndLoadOrder()
    {
        _builder.LibraryLoader.Snapshot = new LibraryFixture().ExistingInstall();
        var library = _builder.BuildLibrary();

        await library.RefreshCommand.ExecuteAsync(null);

        var rows = library.Mods.ToDictionary(row => row.Folder);
        await Assert.That(rows.Count).IsEqualTo(5);
        var backpack = rows["3348894966 Double Backpack Size"];
        await Assert.That(backpack.Title).IsEqualTo("Double Backpack Size");
        await Assert.That(backpack.Source).IsEqualTo("Workshop 3348894966");
        await Assert.That(backpack.StatusText).IsEqualTo("Unknown baseline");
        await Assert.That(backpack.IsActive).IsTrue();
        await Assert.That(backpack.LoadPosition).IsEqualTo(1);
        await Assert.That(rows["MCM"].Source).IsEqualTo("Manual");
        await Assert.That(rows["MCM"].StatusText).IsEqualTo("Not updatable");
        await Assert.That(rows["blvcknwh1te_QM_MCM_IngameMenu"].Dependencies).IsEqualTo("Crynano_ModConfigMenu");
        await Assert.That(rows["ShowHunger"].IsActive).IsFalse();
        await Assert.That(rows["ShowHunger"].StatusText).IsEqualTo("Disabled");
        await Assert.That(rows["ShowHunger"].LoadPosition).IsNull();
        await Assert.That(library.Inactive.Rows.Select(row => row.Folder)).IsEquivalentTo(["ShowHunger"]);
        await Assert.That(library.Active.Rows.Select(row => row.Folder)).IsEquivalentTo(
            ["3348894966 Double Backpack Size", "3469678797 Mod Configuration Menu", "MCM", "blvcknwh1te_QM_MCM_IngameMenu"],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(library.InactiveSummary).IsEqualTo("1 installed, not loaded");
        await Assert.That(library.ActiveSummary).IsEqualTo("4 loaded, in load order");
    }

    [Test]
    public async Task TheDuplicateWarnsOnBothCopies()
    {
        _builder.LibraryLoader.Snapshot = new LibraryFixture().ExistingInstall();
        var library = _builder.BuildLibrary();

        await library.RefreshCommand.ExecuteAsync(null);

        var warned = library.Mods.Where(row => row.HasWarning).ToList();
        await Assert.That(warned.Select(row => row.Folder)).IsEquivalentTo(["3469678797 Mod Configuration Menu", "MCM"]);
        await Assert.That(warned.All(row => row.IsDuplicate)).IsTrue();
        await Assert.That(warned[0].Warning).Contains("Crynano_ModConfigMenu");
        await Assert.That(library.WarningCount).IsEqualTo(2);
        await Assert.That(library.WarningSummary).IsEqualTo("2 warnings");
    }

    [Test]
    public async Task TheScanGoesThroughTheGuard()
    {
        var library = _builder.BuildLibrary();

        await library.RefreshCommand.ExecuteAsync(null);

        await Assert.That(_builder.Guard.Requests).IsEquivalentTo([Operation.Scan]);
        await Assert.That(_builder.LibraryLoader.LoadCount).IsEqualTo(1);
    }

    [Test]
    public async Task WithoutLoadOrder_TheModIsInactive()
    {
        var fixture = new LibraryFixture();
        _builder.LibraryLoader.Snapshot = LibraryFixture.Snapshot([fixture.Mod("MCM", "Crynano_ModConfigMenu")]);
        var library = _builder.BuildLibrary();

        await library.RefreshCommand.ExecuteAsync(null);

        var row = library.Mods.Single();
        await Assert.That(row.IsActive).IsFalse();
        await Assert.That(row.LoadPosition).IsNull();
        await Assert.That(library.Inactive.Rows).Contains(row);
    }

    [Test]
    public async Task ARefreshReplacesTheRows()
    {
        var fixture = new LibraryFixture();
        _builder.LibraryLoader.Snapshot = fixture.ExistingInstall();
        var library = _builder.BuildLibrary();
        await library.RefreshCommand.ExecuteAsync(null);

        _builder.LibraryLoader.Snapshot = LibraryFixture.Snapshot([fixture.WithoutManifest("Broken")]);
        await library.RefreshCommand.ExecuteAsync(null);

        await Assert.That(library.Mods.Single().UniqueModName).IsEqualTo("—");
        await Assert.That(library.Mods.Single().HasWarning).IsTrue();
        await Assert.That(library.Mods.Single().IsDuplicate).IsFalse();
        await Assert.That(library.Mods.Single().CanBeActive).IsFalse();
    }
}