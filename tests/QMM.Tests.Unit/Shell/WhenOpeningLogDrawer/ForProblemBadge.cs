using Microsoft.Extensions.Logging;

using QMM.Core.Logging.Models;
using QMM.Core.Logging.Services;

namespace QMM.Tests.Unit.Shell.WhenOpeningLogDrawer;

public class ForProblemBadge : LogPaneTestBase
{
    [Test]
    public async Task CountsWarningsAndErrors()
    {
        Builder.LogFeed.Add(Entry("info"));
        Builder.LogFeed.Add(Entry("warning", LogLevel.Warning));
        using var pane = Pane();

        Builder.LogFeed.Add(Entry("error", LogLevel.Error));

        await Assert.That(pane.ProblemCount).IsEqualTo(2);
        await Assert.That(pane.ShowsProblemBadge).IsTrue();
    }

    [Test]
    public async Task ProblemsDroppedBeyondTheCapacity_NoLongerCount()
    {
        using var pane = Pane();
        Builder.LogFeed.Add(Entry("warning", LogLevel.Warning));
        Builder.LogFeed.Add(Entry("error", LogLevel.Error));

        for (var i = 0; i < LogFeedLimits.Capacity - 1; i++)
        {
            Builder.LogFeed.Add(Entry($"Entry {i}"));
        }

        await Assert.That(pane.ProblemCount).IsEqualTo(1);

        Builder.LogFeed.Add(Entry("last"));

        await Assert.That(pane.ProblemCount).IsEqualTo(0);
        await Assert.That(pane.ShowsProblemBadge).IsFalse();
    }

    [Test]
    public async Task HidesWhileTheDrawerIsOpen()
    {
        Builder.LogFeed.Add(Entry("warning", LogLevel.Warning));
        using var pane = Pane();

        pane.ToggleCommand.Execute(null);

        await Assert.That(pane.IsOpen).IsTrue();
        await Assert.That(pane.ShowsProblemBadge).IsFalse();
    }

    [Test]
    public async Task HidesWithoutProblems()
    {
        Builder.LogFeed.Add(Entry("info"));
        using var pane = Pane();

        await Assert.That(pane.ShowsProblemBadge).IsFalse();
    }

    [Test]
    public async Task CloseClosesTheDrawer()
    {
        using var pane = Pane();
        pane.IsOpen = true;

        pane.CloseCommand.Execute(null);

        await Assert.That(pane.IsOpen).IsFalse();
    }
}