using QMM.App.Dialogs.Models;
using QMM.App.Operations.Models;
using QMM.Core.Library.Models;
using QMM.Core.ModPrefs.Exceptions;
using QMM.Core.Operations.Models;

namespace QMM.Tests.Unit.Library.WhenTogglingEnabled;

/// <summary>
/// Spec acceptance tests 8 (disable writes <c>Disabled</c>) and 2 (refused by the guard, nothing changes).
/// </summary>
public class ForTheCheckbox : LibraryViewModelTestBase
{
    [Test]
    public async Task Unticking_DisablesTheMod_AndUpdatesTheRow()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        var backpack = Row(library, "3348894966 Double Backpack Size");

        await backpack.ToggleEnabledCommand.ExecuteAsync(null);

        await Assert.That(Builder.Guard.Requests[^1]).IsEqualTo(Operation.EnableDisable);
        await Assert.That(Builder.ModPrefs.Current!.Disabled).Contains("DoubleBackpackSize");
        await Assert.That(backpack.IsEnabled).IsFalse();
        await Assert.That(backpack.Status).IsEqualTo(ModStatus.Disabled);
        await Assert.That(backpack.StatusText).IsEqualTo("Disabled");
    }

    [Test]
    public async Task Ticking_EnablesTheMod()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        var showHunger = Row(library, "ShowHunger");

        await showHunger.ToggleEnabledCommand.ExecuteAsync(null);

        await Assert.That(Builder.ModPrefs.Current!.Disabled).IsEmpty();
        await Assert.That(showHunger.IsEnabled).IsTrue();
        await Assert.That(showHunger.StatusText).IsEqualTo("Not updatable");
    }

    [Test]
    public async Task DisablingADependency_ShowsTheMissingDependency()
    {
        var library = await RefreshedLibrary(Fixture.ObservedMcmOrder() with { Problems = [] });

        await Row(library, "3469678797 Mod Configuration Menu").ToggleEnabledCommand.ExecuteAsync(null);

        await Assert.That(library.Problems.Select(problem => problem.Problem.Kind)).Contains(ModProblemKind.MissingDependency);
    }

    [Test]
    public async Task ARefusedGuard_ChangesNothing()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        Builder.Guard.Decision = GuardDecision.Refused;
        var before = Builder.ModPrefs.Current;
        var row = Row(library, "ShowHunger");
        var notified = 0;
        row.PropertyChanged += (_, e) => notified += e.PropertyName == nameof(row.IsEnabled) ? 1 : 0;

        await row.ToggleEnabledCommand.ExecuteAsync(null);

        await Assert.That(Builder.ModPrefs.Current).IsSameReferenceAs(before);
        await Assert.That(row.IsEnabled).IsFalse();
        await Assert.That(notified).IsEqualTo(1).Because("the checkbox is told the unchanged state again");
    }

    [Test]
    public async Task WithAnUnknownLoadOrder_ItScansAgainInsteadOfGuessing()
    {
        var library = await RefreshedLibrary(LibraryFixtureWithoutLoadOrder());
        Builder.ModPrefs.Current = new ModLoadOrder(["ShowHunger"], []);

        await Row(library, "ShowHunger").ToggleEnabledCommand.ExecuteAsync(null);

        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(0);
        await Assert.That(Builder.LibraryLoader.LoadCount).IsEqualTo(2);
    }

    [Test]
    public async Task AnUnreadableModPrefs_ShowsAnError()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        Builder.ModPrefs.Failure = new ModPrefsUnreadableException("modprefs.json", "it isn't valid JSON");

        await Row(library, "ShowHunger").ToggleEnabledCommand.ExecuteAsync(null);

        var dialog = Builder.Dialogs.Shown.Single();
        await Assert.That(dialog.Kind).IsEqualTo(DialogKind.Error);
        await Assert.That(dialog.Message).Contains("it isn't valid JSON");
        await Assert.That(Row(library, "ShowHunger").IsEnabled).IsFalse();
    }

    [Test]
    public async Task AFolderWithoutManifest_HasNothingToToggle()
    {
        var library = await RefreshedLibrary(Core.Library.Models.LibrarySnapshot.Empty with
        {
            Mods = [Fixture.WithoutManifest("Broken")],
            LoadOrder = new ModLoadOrder([], []),
        });

        await Row(library, "Broken").ToggleEnabledCommand.ExecuteAsync(null);

        await Assert.That(Builder.Guard.Requests).IsEquivalentTo([Operation.Scan]);
    }

    private LibrarySnapshot LibraryFixtureWithoutLoadOrder() =>
        Common.Library.Services.LibraryFixture.Snapshot([Fixture.Mod("ShowHunger", "ShowHunger")]);
}