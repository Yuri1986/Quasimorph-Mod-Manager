using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.VisualTree;

using Microsoft.Extensions.Logging.Abstractions;

using QMM.App.Library.Services;
using QMM.App.Library.ViewModels;
using QMM.App.Library.Views;
using QMM.App.Shell.Services;
using QMM.Core.Library.Services;
using QMM.Core.LoadFailures.Models;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.UI.Library.WhenCheckingPlayerLog;

/// <summary>
/// Spec "Load-failure panel": the Player.log check lists each failed mod with its reason, a hint and Show mod.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldListTheFailures
{
    private readonly HeadlessSession _session;

    public ShouldListTheFailures(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task WithOpenPlayerLog_AndNoShowModForAModThatIsGone()
    {
        var (texts, ids) = await _session.Dispatch(() =>
        {
            var report = new PlayerLogReport(
                DateTimeOffset.UtcNow,
                [new ModLoadFailure("SomeMod", "Could not load file or assembly 'MCM'")],
                Path.Combine(Path.GetTempPath(), "Player.log"));
            var view = new PlayerLogCheckView
            {
                DataContext = new PlayerLogCheckViewModel(
                    report,
                    [],
                    new LogFileOpener(new RecordingShellLauncher(), NullLogger<LogFileOpener>.Instance),
                    new ModDisplayFormatter(new ModSourceDetector(), TimeProvider.System),
                    StringComparison.Ordinal),
            };
            var window = new Window { Content = view };
            window.Show();
            window.UpdateLayout();
            var shownTexts = view.GetVisualDescendants().OfType<TextBlock>()
                .Where(t => t.IsEffectivelyVisible)
                .Select(t => t.Text ?? string.Empty)
                .ToList();
            var buttonIds = view.GetVisualDescendants().OfType<Button>()
                .Where(b => b.IsEffectivelyVisible && b.IsEffectivelyEnabled)
                .Select(AutomationProperties.GetAutomationId)
                .OfType<string>()
                .ToList();
            window.Close();
            return (shownTexts, buttonIds);
        });

        await Assert.That(texts).Contains("1 mod failed to load at the last game start");
        await Assert.That(texts).Contains("SomeMod");
        await Assert.That(texts).Contains("Could not load file or assembly 'MCM'");
        await Assert.That(texts).Contains(PlayerLogCheckViewModel.NotInstalledHint);
        await Assert.That(ids).IsEquivalentTo(["PlayerLog.Close", "PlayerLog.Open"], TUnit.Assertions.Enums.CollectionOrdering.Any);
    }
}