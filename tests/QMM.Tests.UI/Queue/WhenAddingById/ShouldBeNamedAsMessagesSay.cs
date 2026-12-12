using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

using QMM.App.Queue.Models;
using QMM.App.Shell.Views;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.UI.Queue.WhenAddingById;

/// <summary>
/// Messages that point to Add mod ▾ → "Workshop or GitHub link or ID..." (for example the Workshop browser without a web
/// view engine) take its wording from <see cref="AddByLinkMenuText" />, so the top bar's item must read the same.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldBeNamedAsMessagesSay
{
    private readonly HeadlessSession _session;

    public ShouldBeNamedAsMessagesSay(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task TheTopBarsItem_ReadsAsTheSharedWording()
    {
        var header = await _session.Dispatch(() =>
        {
            var window = new MainWindow { DataContext = new MainWindowViewModelBuilder().Build() };
            window.Show();
            var button = window.GetVisualDescendants()
                .OfType<Button>()
                .Single(button => AutomationProperties.GetAutomationId(button) == "TopBar.AddMod");
            var flyout = (MenuFlyout)button.Flyout!;
            flyout.ShowAt(button);
            Dispatcher.UIThread.RunJobs();
            var item = flyout.Items.OfType<MenuItem>().Single(item => AutomationProperties.GetAutomationId(item) == "TopBar.AddMod.ById");
            var text = item.Header as string;
            flyout.Hide();
            window.Close();
            return text;
        });

        await Assert.That(header).IsEqualTo(AddByLinkMenuText.Item);
        await Assert.That(AddByLinkMenuText.Path).StartsWith("Add mod → ");
    }
}