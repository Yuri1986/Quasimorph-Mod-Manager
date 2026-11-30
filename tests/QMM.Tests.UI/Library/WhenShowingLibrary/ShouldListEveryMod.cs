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
/// Spec acceptance test 1 (listing): every folder is listed, IDs for <c>"&lt;id&gt; &lt;Title&gt;"</c> folders and
/// Manual for the others.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldListEveryMod(HeadlessSession session)
{
    [Test]
    public async Task WithItsColumns()
    {
        var rows = await session.Dispatch(async () =>
        {
            var builder = new MainWindowViewModelBuilder();
            builder.LibraryLoader.Snapshot = new LibraryFixture().ExistingInstall();
            var viewModel = builder.Build();
            var window = new MainWindow { DataContext = viewModel };
            window.Show();
            await viewModel.Library.RefreshCommand.ExecuteAsync(null);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            var result = window.GetVisualDescendants()
                .OfType<ListBoxItem>()
                .Select(row => (Id: AutomationProperties.GetAutomationId(row), Row: row))
                .Where(item => item.Id?.StartsWith("Library.Mod.", StringComparison.Ordinal) == true)
                .ToDictionary(
                    item => item.Id!,
                    item => item.Row.GetVisualDescendants()
                        .OfType<TextBlock>()
                        .Where(text => text.Classes.Contains("cell") && text.IsVisible)
                        .Select(text => text.Text ?? string.Empty)
                        .ToList());
            window.Close();
            return result;
        });

        await Assert.That(rows.Count).IsEqualTo(5);
        await Assert.That(rows["Library.Mod.3348894966 Double Backpack Size"])
            .IsEquivalentTo(["Double Backpack Size", "DoubleBackpackSize", "Workshop 3348894966", "1", "Unknown baseline", ""]);
        await Assert.That(rows["Library.Mod.MCM"])
            .IsEquivalentTo(["MCM", "Crynano_ModConfigMenu", "Manual", "2", "Not updatable", ""]);
        await Assert.That(rows["Library.Mod.ShowHunger"]).Contains("Disabled");
    }

    [Test]
    public async Task OrSayThatThereAreNone()
    {
        var (emptyVisible, noProblemsVisible) = await session.Dispatch(() =>
        {
            var window = new MainWindow { DataContext = new MainWindowViewModelBuilder().Build() };
            window.Show();
            var texts = window.GetVisualDescendants().OfType<TextBlock>().ToList();
            var result = (
                texts.Single(t => AutomationProperties.GetAutomationId(t) == "Library.Empty").IsVisible,
                texts.Single(t => AutomationProperties.GetAutomationId(t) == "Library.Problems.None").IsVisible);
            window.Close();
            return result;
        });

        await Assert.That(emptyVisible).IsTrue();
        await Assert.That(noProblemsVisible).IsTrue();
    }
}