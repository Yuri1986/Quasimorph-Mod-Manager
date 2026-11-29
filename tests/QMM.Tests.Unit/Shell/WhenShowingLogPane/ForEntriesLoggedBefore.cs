using QMM.App.Shell.ViewModels;
using QMM.Core.Logging.Services;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.Shell.WhenShowingLogPane;

public class ForEntriesLoggedBefore : LogPaneTestBase
{
    [Test]
    public async Task ShowsThemOldestFirst()
    {
        var feed = new LogFeed();
        feed.Add(Entry("first"));
        feed.Add(Entry("second"));

        using var pane = new LogPaneViewModel(feed, new ImmediateUiDispatcher());

        await Assert.That(pane.Entries.Select(e => e.Message)).IsEquivalentTo(["first", "second"]);
    }
}