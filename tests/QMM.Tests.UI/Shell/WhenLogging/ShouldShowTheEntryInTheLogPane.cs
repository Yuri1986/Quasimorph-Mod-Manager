using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

using Microsoft.Extensions.Logging;

using QMM.App.Shell.Views;
using QMM.App.Threading.Services;
using QMM.Core.Logging.Models;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.UI.Shell.WhenLogging;

[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldShowTheEntryInTheLogPane
{
    private readonly HeadlessSession _session;

    public ShouldShowTheEntryInTheLogPane(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task LoggedFromAnotherThread()
    {
        var texts = await _session.Dispatch(async () =>
        {
            var builder = new MainWindowViewModelBuilder { Dispatcher = new AvaloniaUiDispatcher() };
            var viewModel = builder.Build();
            viewModel.LogPane.IsOpen = true;
            var window = new MainWindow { DataContext = viewModel };
            window.Show();

            await Task.Run(() => builder.LogFeed.Add(
                new LogFeedEntry(DateTimeOffset.UtcNow, LogLevel.Information, "Test", "Installed SampleMod", null)));

            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            var list = window.GetVisualDescendants()
                .OfType<ListBox>()
                .Single(l => AutomationProperties.GetAutomationId(l) == "LogPane.Entries");
            var result = list.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text).ToList();
            window.Close();
            return result;
        });

        await Assert.That(texts).Contains("Installed SampleMod");
        await Assert.That(texts).Contains("INF");
    }
}