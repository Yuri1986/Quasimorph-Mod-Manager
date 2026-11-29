using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

using QMM.App.Shell.Views;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.UI.Library.WhenShowingLibrary;

/// <summary>
/// Spec acceptance test 6: the duplicate <c>Crynano_ModConfigMenu</c> shows in the Problems panel with "keep one".
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldOfferKeepOneForDuplicates(HeadlessSession session)
{
    [Test]
    public async Task AndRemoveTheOtherFolderWhenOneIsKept()
    {
        var (header, problemText, buttons, removed) = await session.Dispatch(async () =>
        {
            var builder = new MainWindowViewModelBuilder();
            builder.LibraryLoader.Snapshot = new LibraryFixture().ExistingInstall();
            var viewModel = builder.Build();
            var window = new MainWindow { DataContext = viewModel };
            window.Show();
            await viewModel.Library.RefreshCommand.ExecuteAsync(null);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            var controls = window.GetVisualDescendants().OfType<Control>().ToList();
            T Find<T>(string id)
                where T : Control =>
                controls.OfType<T>().Single(c => AutomationProperties.GetAutomationId(c) == id);
            var keepButtons = controls.OfType<Button>()
                .Where(b => AutomationProperties.GetAutomationId(b)?.StartsWith("Library.Problem.Keep.", StringComparison.Ordinal) == true)
                .Select(b => AutomationProperties.GetAutomationId(b)!)
                .ToList();
            var headerText = Find<TextBlock>("Library.Problems.Header").Text;
            var text = Find<TextBlock>("Library.Problem.Text").Text;

            var keepWorkshopCopy = Find<Button>("Library.Problem.Keep.3469678797 Mod Configuration Menu");
            keepWorkshopCopy.Command!.Execute(keepWorkshopCopy.CommandParameter);
            Dispatcher.UIThread.RunJobs();
            window.Close();
            return (headerText, text, keepButtons, builder.Removal.Requests.Count(mod => mod.Folder == "MCM"));
        });

        await Assert.That(header).IsEqualTo("Problems (1)");
        await Assert.That(problemText!).Contains("Crynano_ModConfigMenu");
        await Assert.That(buttons)
            .IsEquivalentTo(["Library.Problem.Keep.3469678797 Mod Configuration Menu", "Library.Problem.Keep.MCM"]);
        await Assert.That(removed).IsEqualTo(1);
    }
}