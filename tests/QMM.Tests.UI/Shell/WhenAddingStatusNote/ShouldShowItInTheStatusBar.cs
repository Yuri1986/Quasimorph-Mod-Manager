using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.VisualTree;

using Microsoft.Extensions.Logging.Abstractions;

using QMM.App.ModUpdates.ViewModels;
using QMM.App.Shell.Services;
using QMM.App.Shell.ViewModels;
using QMM.App.Shell.Views;
using QMM.App.Threading.Services;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.ModUpdates.Services;
using QMM.Tests.Common.Shell.Services;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.UI.Shell.WhenAddingStatusNote;

[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldShowItInTheStatusBar
{
    private readonly HeadlessSession _session;

    public ShouldShowItInTheStatusBar(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task AsText()
    {
        var texts = await _session.Dispatch(() =>
        {
            var notes = new StatusNotes(new ImmediateUiDispatcher());
            var builder = new MainWindowViewModelBuilder();
            var library = builder.BuildLibrary();
            var viewModel = new StatusBarViewModel(
                notes,
                new ModUpdatesViewModel(new RecordingModUpdateWorkflow(), new RecordingModPinWorkflow(), new ImmediateUiDispatcher(), new ElapsedProgressFactory(TimeProvider.System), NullLogger<ModUpdatesViewModel>.Instance),
                library,
                builder.Game,
                builder.Dialogs,
                builder.BuildLogPane(),
                builder.BuildQueue(library, notes),
                builder.Markers);
            var view = new StatusBarView { DataContext = viewModel };
            var window = new Window { Content = view };
            window.Show();

            notes.Add("Couldn't check for updates: offline");
            window.UpdateLayout();
            var result = view.GetVisualDescendants()
                .OfType<ItemsControl>()
                .Single(c => AutomationProperties.GetAutomationId(c) == "StatusBar.Notes")
                .GetVisualDescendants()
                .OfType<TextBlock>()
                .Select(t => t.Text ?? string.Empty)
                .ToList();

            window.Close();
            return result;
        });

        await Assert.That(texts).IsEquivalentTo(["Couldn't check for updates: offline"]);
    }
}