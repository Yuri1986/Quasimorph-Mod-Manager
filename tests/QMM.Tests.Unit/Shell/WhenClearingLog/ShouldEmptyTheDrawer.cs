using Microsoft.Extensions.Logging;

using QMM.App.Shell.Models;

namespace QMM.Tests.Unit.Shell.WhenClearingLog;

public class ShouldEmptyTheDrawer : LogPaneTestBase
{
    [Test]
    public async Task AndStartANewLogFile()
    {
        Builder.LogFeed.Add(Entry("one"));
        Builder.LogFeed.Add(Entry("two", LogLevel.Error));
        using var pane = Pane();

        await pane.ClearCommand.ExecuteAsync(null);

        await Assert.That(pane.Entries).IsEmpty();
        await Assert.That(pane.FilteredText()).IsEmpty();
        await Assert.That(Builder.NewLogFile.Starts).IsEqualTo(1);
    }

    [Test]
    public async Task WhateverTheFilterShows()
    {
        Builder.LogFeed.Add(Entry("info"));
        Builder.LogFeed.Add(Entry("warning", LogLevel.Warning));
        using var pane = Pane();
        pane.Filter = LogFilter.Warnings;

        await pane.ClearCommand.ExecuteAsync(null);
        pane.Filter = LogFilter.All;

        await Assert.That(pane.Entries).IsEmpty();
    }

    [Test]
    public async Task AndResetTheProblemBadge()
    {
        Builder.LogFeed.Add(Entry("warning", LogLevel.Warning));
        using var pane = Pane();

        await pane.ClearCommand.ExecuteAsync(null);

        await Assert.That(pane.ProblemCount).IsEqualTo(0);
        await Assert.That(pane.ShowsProblemBadge).IsFalse();
    }

    [Test]
    public async Task AndShowEntriesLoggedAfterwards()
    {
        Builder.LogFeed.Add(Entry("before"));
        using var pane = Pane();

        await pane.ClearCommand.ExecuteAsync(null);
        Builder.LogFeed.Add(Entry("after", LogLevel.Warning));

        await Assert.That(pane.Entries.Select(entry => entry.Message)).IsEquivalentTo(["after"]);
        await Assert.That(pane.ProblemCount).IsEqualTo(1);
    }
}