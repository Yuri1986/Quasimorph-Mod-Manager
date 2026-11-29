using QMM.App.Shell.ViewModels;
using QMM.Core.Logging.Services;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.Shell.WhenShowingLogPane;

public class ForNewEntry : LogPaneTestBase
{
    [Test]
    public async Task AddsItAtTheEnd()
    {
        var feed = new LogFeed();
        feed.Add(Entry("old"));
        using var pane = new LogPaneViewModel(feed, new ImmediateUiDispatcher());

        feed.Add(Entry("new"));

        await Assert.That(pane.Entries.Select(e => e.Message)).IsEquivalentTo(["old", "new"]);
    }

    [Test]
    public async Task DropsTheOldestBeyondTheCapacity()
    {
        var feed = new LogFeed();
        using var pane = new LogPaneViewModel(feed, new ImmediateUiDispatcher());

        for (var i = 0; i < LogFeed.Capacity + 3; i++)
        {
            feed.Add(Entry($"Entry {i}"));
        }

        await Assert.That(pane.Entries.Count).IsEqualTo(LogFeed.Capacity);
        await Assert.That(pane.Entries[0].Message).IsEqualTo("Entry 3");
    }

    [Test]
    public async Task IgnoresItAfterDisposal()
    {
        var feed = new LogFeed();
        var pane = new LogPaneViewModel(feed, new ImmediateUiDispatcher());
        pane.Dispose();

        feed.Add(Entry("late"));

        await Assert.That(pane.Entries).IsEmpty();
    }
}