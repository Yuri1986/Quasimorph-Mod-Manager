using Microsoft.Extensions.Logging;

using QMM.App.Shell.Models;

namespace QMM.Tests.Unit.Shell.WhenFilteringLog;

public class ForEachFilter : LogPaneTestBase
{
    [Test]
    [Arguments(LogFilter.All, new[] { "error", "warning", "info", "debug" })]
    [Arguments(LogFilter.Info, new[] { "info", "debug" })]
    [Arguments(LogFilter.Warnings, new[] { "warning" })]
    [Arguments(LogFilter.Errors, new[] { "error" })]
    public async Task ShowsOnlyTheMatchingEntries(LogFilter filter, string[] expected)
    {
        Builder.LogFeed.Add(Entry("debug", LogLevel.Debug));
        Builder.LogFeed.Add(Entry("info"));
        Builder.LogFeed.Add(Entry("warning", LogLevel.Warning));
        using var pane = Pane();
        Builder.LogFeed.Add(Entry("error", LogLevel.Error));

        pane.Filter = filter;

        await Assert.That(pane.Entries.Select(e => e.Message)).IsEquivalentTo(expected);
    }

    [Test]
    public async Task HidesANewEntryThatDoesNotMatch()
    {
        using var pane = Pane();
        pane.Filter = LogFilter.Warnings;

        Builder.LogFeed.Add(Entry("info"));

        await Assert.That(pane.Entries).IsEmpty();
    }

    [Test]
    public async Task MarksTheChosenChip()
    {
        using var pane = Pane();

        pane.Filters.Single(f => f.Filter == LogFilter.Errors).PickCommand.Execute(null);

        await Assert.That(pane.Filter).IsEqualTo(LogFilter.Errors);
        await Assert.That(pane.Filters.Where(f => f.IsSelected).Select(f => f.Label)).IsEquivalentTo(["Errors"]);
        await Assert.That(pane.Filters.Select(f => f.AutomationId))
            .IsEquivalentTo(["LogPane.Filter.All", "LogPane.Filter.Info", "LogPane.Filter.Warnings", "LogPane.Filter.Errors"]);
    }
}