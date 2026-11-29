using QMM.Core.Library.Models;
using QMM.Core.Operations.Models;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Library.WhenRefreshingLibrary;

/// <summary>
/// Spec acceptance tests 1 (listing) and 6 (the duplicate in the Problems panel).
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
        await Assert.That(backpack.IsEnabled).IsTrue();
        await Assert.That(backpack.LoadPosition).IsEqualTo(1);
        await Assert.That(rows["MCM"].Source).IsEqualTo("Manual");
        await Assert.That(rows["MCM"].StatusText).IsEqualTo("Not updatable");
        await Assert.That(rows["blvcknwh1te_QM_MCM_IngameMenu"].Dependencies).IsEqualTo("Crynano_ModConfigMenu");
        await Assert.That(rows["ShowHunger"].IsEnabled).IsFalse();
        await Assert.That(rows["ShowHunger"].StatusText).IsEqualTo("Disabled");
        await Assert.That(rows["ShowHunger"].LoadPosition).IsEqualTo(4);
    }

    [Test]
    public async Task TheDuplicateOffersToKeepEitherFolder()
    {
        _builder.LibraryLoader.Snapshot = new LibraryFixture().ExistingInstall();
        var library = _builder.BuildLibrary();

        await library.RefreshCommand.ExecuteAsync(null);

        var duplicate = library.Problems.Single();
        await Assert.That(duplicate.Problem.Kind).IsEqualTo(ModProblemKind.DuplicateUniqueModName);
        await Assert.That(duplicate.Text).Contains("Crynano_ModConfigMenu");
        await Assert.That(duplicate.KeepOptions.Select(option => option.Folder))
            .IsEquivalentTo(["3469678797 Mod Configuration Menu", "MCM"]);
        await Assert.That(library.ProblemsHeader).IsEqualTo("Problems (1)");
        await Assert.That(library.HasNoProblems).IsFalse();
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
    public async Task WithoutLoadOrder_EnabledAndPositionAreUnknown()
    {
        var fixture = new LibraryFixture();
        _builder.LibraryLoader.Snapshot = LibraryFixture.Snapshot([fixture.Mod("MCM", "Crynano_ModConfigMenu")]);
        var library = _builder.BuildLibrary();

        await library.RefreshCommand.ExecuteAsync(null);

        var row = library.Mods.Single();
        await Assert.That(row.IsEnabled).IsNull();
        await Assert.That(row.LoadPosition).IsNull();
        await Assert.That(row.LoadPositionText).IsEqualTo("—");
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
        await Assert.That(library.Problems.Single().Problem.Kind).IsEqualTo(ModProblemKind.MissingManifest);
        await Assert.That(library.Problems.Single().HasKeepOptions).IsFalse();
    }
}