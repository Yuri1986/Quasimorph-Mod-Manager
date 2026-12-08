using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

using Microsoft.Extensions.Logging;

using QMM.App.Shell.Views;
using QMM.Core.Logging.Models;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.UI.Shell.WhenOpeningLogDrawer;

[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldShowFiltersAndActions
{
    private readonly HeadlessSession _session;

    public ShouldShowFiltersAndActions(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task FromTheStatusBarLogButton()
    {
        var (badgeBefore, ids, badgeAfter, closed) = await _session.Dispatch(() =>
        {
            var builder = new MainWindowViewModelBuilder();
            builder.LogFeed.Add(new LogFeedEntry(DateTimeOffset.UtcNow, LogLevel.Warning, "Test", "Careful", null));
            var window = new MainWindow { DataContext = builder.Build() };
            window.Show();
            window.UpdateLayout();

            string? Badge() => window.GetVisualDescendants().OfType<TextBlock>()
                .Where(t => AutomationProperties.GetAutomationId(t) == "StatusBar.Log.ProblemCount" && t.IsEffectivelyVisible)
                .Select(t => t.Text)
                .SingleOrDefault();
            Button ButtonWithId(string id) => window.GetVisualDescendants().OfType<Button>()
                .Single(b => AutomationProperties.GetAutomationId(b) == id);

            var before = Badge();
            ButtonWithId("StatusBar.Log").Command!.Execute(null);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            var shown = window.GetVisualDescendants().OfType<Button>()
                .Where(b => b.IsEffectivelyVisible)
                .Select(AutomationProperties.GetAutomationId)
                .OfType<string>()
                .Where(id => id.StartsWith("LogPane.", StringComparison.Ordinal))
                .ToList();
            var after = Badge();
            ButtonWithId("LogPane.Close").Command!.Execute(null);
            window.UpdateLayout();
            var isClosed = !ButtonWithId("LogPane.Close").IsEffectivelyVisible;
            window.Close();
            return (before, shown, after, isClosed);
        });

        await Assert.That(badgeBefore).IsEqualTo("1");
        await Assert.That(ids).IsEquivalentTo([
            "LogPane.Filter.All", "LogPane.Filter.Info", "LogPane.Filter.Warnings", "LogPane.Filter.Errors",
            "LogPane.Copy", "LogPane.Clear", "LogPane.Export", "LogPane.OpenLogFolder", "LogPane.Close",
        ]);
        await Assert.That(badgeAfter).IsNull();
        await Assert.That(closed).IsTrue();
    }
}