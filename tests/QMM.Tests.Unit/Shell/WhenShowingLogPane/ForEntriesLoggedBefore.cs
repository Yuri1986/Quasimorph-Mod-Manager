namespace QMM.Tests.Unit.Shell.WhenShowingLogPane;

public class ForEntriesLoggedBefore : LogPaneTestBase
{
    [Test]
    public async Task ShowsThemNewestFirst()
    {
        Builder.LogFeed.Add(Entry("first"));
        Builder.LogFeed.Add(Entry("second"));

        using var pane = Pane();

        await Assert.That(pane.Entries.Select(e => e.Message)).IsEquivalentTo(["second", "first"]);
    }
}