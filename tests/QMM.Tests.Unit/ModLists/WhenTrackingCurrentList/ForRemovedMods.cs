using QMM.Core.Library.Models;
using QMM.Core.ModLists.Models;

namespace QMM.Tests.Unit.ModLists.WhenTrackingCurrentList;

/// <summary>
/// Removing a mod of the current list makes Save write the list (issue #132); a list's missing mod doesn't.
/// </summary>
public class ForRemovedMods : CurrentListTrackerTestBase
{
    [Test]
    public async Task RemovingAModOfTheCurrentList_LightsSave_WithoutLoadOrderChanges()
    {
        await StartAsync(new ModLoadOrder(["A", "B"], []), "A", "B");

        Rescan(new ModLoadOrder(["A"], []), "A");

        await Assert.That(Staged.HasChanges).IsTrue();
        await Assert.That(Staged.ChangeCount).IsEqualTo(1);
        await Assert.That(Staged.HasOrderChanges).IsFalse();
    }

    [Test]
    public async Task AMissingModThatWasNeverInstalled_DoesNotLightSave()
    {
        await StartAsync(new ModLoadOrder(["A"], []), "A");

        await Assert.That(Staged.HasChanges).IsFalse();
    }

    [Test]
    public async Task OnceTheListIsSavedWithoutTheMod_SaveGoesOut()
    {
        await StartAsync(new ModLoadOrder(["A", "B"], []), "A", "B");
        Rescan(new ModLoadOrder(["A"], []), "A");

        await Session.PutAsync(new ModList("Main", [new ModListEntry("A")]), makeCurrent: true);

        await Assert.That(Staged.HasChanges).IsFalse();
    }
}