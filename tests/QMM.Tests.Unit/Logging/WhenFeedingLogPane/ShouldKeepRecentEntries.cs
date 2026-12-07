using Microsoft.Extensions.Logging;

using QMM.Core.Logging.Models;
using QMM.Core.Logging.Services;

namespace QMM.Tests.Unit.Logging.WhenFeedingLogPane;

public class ShouldKeepRecentEntries
{
    private static LogFeedEntry Entry(int number) =>
        new(DateTimeOffset.UnixEpoch, LogLevel.Information, "Test", $"Entry {number}", null);

    [Test]
    public async Task UpToTheCapacity_OldestFirst()
    {
        var feed = new LogFeed();
        for (var i = 0; i < LogFeedLimits.Capacity + 5; i++)
        {
            feed.Add(Entry(i));
        }

        var recent = feed.GetRecent();

        await Assert.That(recent.Count).IsEqualTo(LogFeedLimits.Capacity);
        await Assert.That(recent[0].Message).IsEqualTo("Entry 5");
        await Assert.That(recent[^1].Message).IsEqualTo($"Entry {LogFeedLimits.Capacity + 4}");
    }

    [Test]
    public async Task AndAnnounceEachNewOne()
    {
        var feed = new LogFeed();
        var announced = new List<LogFeedEntry>();
        feed.EntryAdded += (_, entry) => announced.Add(entry);

        feed.Add(Entry(1));

        await Assert.That(announced).IsEquivalentTo([Entry(1)]);
    }
}