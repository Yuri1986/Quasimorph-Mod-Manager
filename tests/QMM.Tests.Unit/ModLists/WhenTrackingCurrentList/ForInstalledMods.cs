using QMM.Core.Library.Models;

namespace QMM.Tests.Unit.ModLists.WhenTrackingCurrentList;

/// <summary>
/// A newly installed mod starts inactive (issue #133), unless the current list names it (a loaded list's missing mod):
/// then it joins the Active list, staged, so Save lights (issue #125).
/// </summary>
public class ForInstalledMods : CurrentListTrackerTestBase
{
    [Test]
    public async Task AModTheListDoesNotName_StaysInactive()
    {
        await StartAsync(new ModLoadOrder(["A"], []), "A");

        Rescan(new ModLoadOrder(["A", "New"], ["New"]), "A", "New");
        Dispatcher.RunQueued();

        await Assert.That(ActiveNames()).IsEqualTo("A");
        await Assert.That(Staged.HasChanges).IsFalse();
    }

    [Test]
    public async Task AModOfTheCurrentList_JoinsTheActiveList_Staged()
    {
        await StartAsync(new ModLoadOrder(["A"], []), "A");

        Rescan(new ModLoadOrder(["A", "B"], ["B"]), "A", "B");
        Dispatcher.RunQueued();

        await Assert.That(ActiveNames()).IsEqualTo("A,B");
        await Assert.That(Staged.OrderChangeCount).IsEqualTo(1);
    }

    [Test]
    public async Task TheFirstScan_ActivatesNothing()
    {
        await Session.LoadAsync();
        ListTracker.Start();

        Load(new ModLoadOrder(["A", "B"], ["B"]), "A", "B");
        Dispatcher.RunQueued();

        await Assert.That(ActiveNames()).IsEqualTo("A");
    }
}