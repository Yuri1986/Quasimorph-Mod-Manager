using QMM.Core.Logging.Models;
using QMM.Core.Logging.Services;

namespace QMM.Tests.Unit.Shell.WhenShowingLogPane;

public class ForNewEntry : LogPaneTestBase
{
    [Test]
    public async Task AddsItAtTheTop()
    {
        Builder.LogFeed.Add(Entry("old"));
        using var pane = Pane();

        Builder.LogFeed.Add(Entry("new"));

        await Assert.That(pane.Entries.Select(e => e.Message)).IsEquivalentTo(["new", "old"]);
    }

    [Test]
    public async Task DropsTheOldestBeyondTheCapacity()
    {
        using var pane = Pane();

        for (var i = 0; i < LogFeedLimits.Capacity + 3; i++)
        {
            Builder.LogFeed.Add(Entry($"Entry {i}"));
        }

        await Assert.That(pane.Entries.Count).IsEqualTo(LogFeedLimits.Capacity);
        await Assert.That(pane.Entries[^1].Message).IsEqualTo("Entry 3");
        await Assert.That(pane.Entries[0].Message).IsEqualTo($"Entry {LogFeedLimits.Capacity + 2}");
    }

    [Test]
    public async Task IgnoresItAfterDisposal()
    {
        var pane = Pane();
        pane.Dispose();

        Builder.LogFeed.Add(Entry("late"));

        await Assert.That(pane.Entries).IsEmpty();
    }
}