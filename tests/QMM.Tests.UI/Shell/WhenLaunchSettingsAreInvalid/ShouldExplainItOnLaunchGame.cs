using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.VisualTree;

using QMM.App.Shell.Services;
using QMM.App.Shell.ViewModels;
using QMM.App.Shell.Views;
using QMM.Core.Operations.Models;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Shell.Services;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.UI.Shell.WhenLaunchSettingsAreInvalid;

/// <summary>
/// Spec "Operation guard": a command whose settings are invalid stays enabled and explains them in its tooltip. The
/// status bar's Launch game shows the Launch operation's marker, not the mod update step.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldExplainItOnLaunchGame
{
    private readonly HeadlessSession _session;

    public ShouldExplainItOnLaunchGame(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task InTheTooltip()
    {
        var (before, after) = await _session.Dispatch(() =>
        {
            var notes = new StatusNotes(new ImmediateUiDispatcher());
            var builder = new MainWindowViewModelBuilder();
            var library = builder.BuildLibrary();
            var viewModel = new StatusBarViewModel(
                notes,
                builder.BuildModUpdates(),
                library,
                builder.Game,
                builder.Dialogs,
                builder.BuildLogPane(),
                builder.BuildQueue(library, notes),
                builder.Markers);
            var view = new StatusBarView { DataContext = viewModel };
            var window = new Window { Content = view };
            window.Show();
            var launch = view.GetVisualDescendants()
                .OfType<Button>()
                .Single(button => AutomationProperties.GetAutomationId(button) == "StatusBar.LaunchGame");

            var tipBefore = ToolTip.GetTip(launch) as string;
            builder.Markers[Operation.Launch].Update(["The game folder isn't set."]);
            window.UpdateLayout();
            var tipAfter = ToolTip.GetTip(launch) as string;

            window.Close();
            return (tipBefore, tipAfter);
        });

        await Assert.That(before).IsEqualTo("Start Quasimorph");
        await Assert.That(after).IsEqualTo($"Setup needed:{Environment.NewLine}The game folder isn't set.");
    }
}