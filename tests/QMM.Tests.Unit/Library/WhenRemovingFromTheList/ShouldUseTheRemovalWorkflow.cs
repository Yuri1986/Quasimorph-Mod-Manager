namespace QMM.Tests.Unit.Library.WhenRemovingFromTheList;

/// <summary>
/// Spec "Remove": the library row's Remove goes through the removal workflow (guard, confirmation, report).
/// </summary>
public class ShouldUseTheRemovalWorkflow : LibraryViewModelTestBase
{
    [Test]
    public async Task ForTheRowsMod_ThenScanAgain()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        await Row(library, "ShowHunger").RemoveCommand.ExecuteAsync(null);

        await Assert.That(Builder.Removal.Requests.Select(mod => mod.Folder)).IsEquivalentTo(["ShowHunger"]);
        await Assert.That(Builder.LibraryLoader.LoadCount).IsEqualTo(2);
    }

    [Test]
    public async Task WithoutScanningAgain_WhenCancelledOrRefused()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        Builder.Removal.Result = false;

        await Row(library, "ShowHunger").RemoveCommand.ExecuteAsync(null);

        await Assert.That(Builder.Removal.Requests).Count().IsEqualTo(1);
        await Assert.That(Builder.LibraryLoader.LoadCount).IsEqualTo(1);
    }
}