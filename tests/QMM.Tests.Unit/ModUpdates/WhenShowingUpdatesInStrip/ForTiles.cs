using QMM.App.ModUpdates.ViewModels;
using QMM.Core.ModUpdates.Models;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.ModUpdates.WhenShowingUpdatesInStrip;

public class ForTiles
{
    private readonly UpdateStripViewModel _strip = new(new ImmediateUiDispatcher());

    private static ModUpdateItemProgress Item(string key, ModUpdateItemStage stage, string? error = null) =>
        new(key, $"Mod {key}", ModUpdateItemKind.Workshop, stage, error);

    [Test]
    public async Task EachReportedItem_GetsATileWithItsStage()
    {
        _strip.Report(Item("a", ModUpdateItemStage.Waiting));
        _strip.Report(Item("b", ModUpdateItemStage.Waiting));
        _strip.Report(Item("a", ModUpdateItemStage.Downloading));

        await Assert.That(_strip.HasTiles).IsTrue();
        await Assert.That(_strip.Tiles.Select(tile => tile.StatusText)).IsEquivalentTo(["Downloading update", "Update waiting"]);
        await Assert.That(_strip.Summary).IsEqualTo("2 left · hides when done");
    }

    [Test]
    public async Task InstallingIsShownAfterTheDownload()
    {
        _strip.Report(Item("a", ModUpdateItemStage.Downloading));
        _strip.Report(Item("a", ModUpdateItemStage.Installing));

        await Assert.That(_strip.Tiles.Single().StatusText).IsEqualTo("Installing");
    }

    [Test]
    public async Task AnUpdatedItem_LosesItsTile()
    {
        _strip.Report(Item("a", ModUpdateItemStage.Downloading));

        _strip.Report(Item("a", ModUpdateItemStage.Updated));

        await Assert.That(_strip.HasTiles).IsFalse();
    }

    [Test]
    public async Task AFailedItem_KeepsItsTileWithTheReason_UntilCleared()
    {
        _strip.Report(Item("a", ModUpdateItemStage.Failed, "It was removed from the Workshop."));
        var tile = _strip.Tiles.Single();
        var (isFailed, error, summary) = (tile.IsFailed, tile.Error, _strip.Summary);

        _strip.Clear();

        await Assert.That(isFailed).IsTrue();
        await Assert.That(error).IsEqualTo("It was removed from the Workshop.");
        await Assert.That(summary).IsEqualTo("0 left · hides when done");
        await Assert.That(_strip.HasTiles).IsFalse();
    }

    [Test]
    public async Task TheAutomationIdNamesTheItem()
    {
        _strip.Report(Item("workshop:42", ModUpdateItemStage.Waiting));

        await Assert.That(_strip.Tiles.Single().AutomationId).IsEqualTo("Queue.Update.workshop:42");
    }
}