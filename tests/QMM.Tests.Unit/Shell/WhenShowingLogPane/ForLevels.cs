using Microsoft.Extensions.Logging;

using QMM.App.Shell.ViewModels;

namespace QMM.Tests.Unit.Shell.WhenShowingLogPane;

public class ForLevels : LogPaneTestBase
{
    [Test]
    [Arguments(LogLevel.Trace, "VRB")]
    [Arguments(LogLevel.Debug, "DBG")]
    [Arguments(LogLevel.Information, "INF")]
    [Arguments(LogLevel.Warning, "WRN")]
    [Arguments(LogLevel.Error, "ERR")]
    [Arguments(LogLevel.Critical, "FTL")]
    public async Task UsesTheLogFileAbbreviation(LogLevel level, string expected)
    {
        var row = new LogEntryViewModel(Entry("x", level));

        await Assert.That(row.Level).IsEqualTo(expected);
    }

    [Test]
    public async Task HighlightsWarningsAndErrors()
    {
        await Assert.That(new LogEntryViewModel(Entry("x", LogLevel.Warning)).IsWarning).IsTrue();
        await Assert.That(new LogEntryViewModel(Entry("x", LogLevel.Error)).IsError).IsTrue();
        await Assert.That(new LogEntryViewModel(Entry("x", LogLevel.Critical)).IsError).IsTrue();
        await Assert.That(new LogEntryViewModel(Entry("x", LogLevel.Information)).IsError).IsFalse();
        await Assert.That(new LogEntryViewModel(Entry("x", LogLevel.Information)).IsWarning).IsFalse();
    }
}