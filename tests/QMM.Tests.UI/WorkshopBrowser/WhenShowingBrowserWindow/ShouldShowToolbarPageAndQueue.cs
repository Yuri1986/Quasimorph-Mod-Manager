using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

using QMM.App.WorkshopBrowser.Models;
using QMM.App.WorkshopBrowser.Views;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Shell.Services;
using QMM.Tests.Common.WorkshopBrowser.Services;

namespace QMM.Tests.UI.WorkshopBrowser.WhenShowingBrowserWindow;

/// <summary>
/// Spec "Workshop browser", window: the toolbar, the web view (a fake here, since the native one can't run headless)
/// and the queue panel docked on the right; without an engine, the explanation instead of the page.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldShowToolbarPageAndQueue
{
    private readonly HeadlessSession _session;

    public ShouldShowToolbarPageAndQueue(HeadlessSession session)
    {
        _session = session;
    }

    private static Dictionary<string, Control> ById(Window window) => window.GetVisualDescendants()
        .OfType<Control>()
        .Where(control => AutomationProperties.GetAutomationId(control) is not null)
        .GroupBy(control => AutomationProperties.GetAutomationId(control)!)
        .ToDictionary(group => group.Key, group => group.First());

    [Test]
    public async Task OnAnItemPage()
    {
        var (buttons, address, pageShown, missingShown, queueShown) = await _session.Dispatch(() =>
        {
            var builder = new WorkshopBrowserViewModelBuilder();
            var viewModel = builder.Build();
            var window = new WorkshopBrowserWindow { DataContext = viewModel, Queue = new MainWindowViewModelBuilder().Build().Queue };
            window.Show();
            builder.WebViews.Last.Follow(new Uri("https://steamcommunity.com/sharedfiles/filedetails/?id=3348894966"));
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            var controls = ById(window);
            var states = controls.Values.OfType<Button>()
                .Where(button => AutomationProperties.GetAutomationId(button)!.StartsWith("WorkshopBrowser.", StringComparison.Ordinal))
                .ToDictionary(button => AutomationProperties.GetAutomationId(button)!, button => button.IsEffectivelyEnabled);
            var text = ((TextBox)controls["WorkshopBrowser.Address"]).Text;
            var page = window.GetVisualDescendants().OfType<TextBlock>().Any(block => block.Name == "FakeWebView" && block.IsEffectivelyVisible);
            var missing = controls.TryGetValue("WorkshopBrowser.EngineMissing", out var explanation) && explanation.IsEffectivelyVisible;
            var queue = controls.ContainsKey("Queue.Download") && controls["Queue"].IsEffectivelyVisible;
            window.Close();
            return (states, text, page, missing, queue);
        });

        await Assert.That(buttons).IsEquivalentTo(new Dictionary<string, bool>
        {
            ["WorkshopBrowser.Back"] = true,
            ["WorkshopBrowser.Forward"] = false,
            ["WorkshopBrowser.Reload"] = true,
            ["WorkshopBrowser.Home"] = true,
            ["WorkshopBrowser.AddToQueue"] = true,
        });
        await Assert.That(address).IsEqualTo("https://steamcommunity.com/sharedfiles/filedetails/?id=3348894966");
        await Assert.That(pageShown).IsTrue();
        await Assert.That(missingShown).IsFalse();
        await Assert.That(queueShown).IsTrue();
    }

    [Test]
    public async Task OrExplainWhichEngineToInstall()
    {
        var (message, addEnabled, homeEnabled, closedViewModel) = await _session.Dispatch(() =>
        {
            var builder = new WorkshopBrowserViewModelBuilder();
            builder.Engine.Status = new WebViewEngineStatus(false, null, "WebKitGtk library is not installed.");
            var viewModel = builder.Build();
            var window = new WorkshopBrowserWindow { DataContext = viewModel, Queue = new MainWindowViewModelBuilder().Build().Queue };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var controls = ById(window);
            var text = controls["WorkshopBrowser.EngineMissing"] is TextBlock { IsEffectivelyVisible: true } block ? block.Text : null;
            var add = controls["WorkshopBrowser.AddToQueue"].IsEffectivelyEnabled;
            var home = controls["WorkshopBrowser.Home"].IsEffectivelyEnabled;
            window.Close();
            return (text, add, home, viewModel.IsOpen);
        });

        await Assert.That(message).Contains(WorkshopBrowserViewModelBuilder.EngineHint);
        await Assert.That(addEnabled).IsFalse();
        await Assert.That(homeEnabled).IsFalse();
        await Assert.That(closedViewModel).IsFalse();
    }

    [Test]
    public async Task AndDisposeTheWebViewWhenClosed()
    {
        var disposed = await _session.Dispatch(() =>
        {
            var builder = new WorkshopBrowserViewModelBuilder();
            var window = new WorkshopBrowserWindow { DataContext = builder.Build() };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.Close();
            Dispatcher.UIThread.RunJobs();
            return builder.WebViews.Last.IsDisposed;
        });

        await Assert.That(disposed).IsTrue();
    }
}