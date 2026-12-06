using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

using QMM.App.Library.Views;
using QMM.App.Shell.Views;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.UI.Shell.WhenResizingPanes;

/// <summary>
/// Spec "Library view", resizable panes (issue #76): the details panel and the two lists are separated by splitters,
/// keep their proportions when the window is resized or maximized, and the dragged sizes are saved. Runs headless on
/// Windows and Linux alike.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldKeepThePaneProportions
{
    private const double Tolerance = 0.01;

    private readonly HeadlessSession _session;

    public ShouldKeepThePaneProportions(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task SavedSizes_AreAppliedAndSurviveAResize()
    {
        var (atOpen, afterResize) = await _session.Dispatch(() =>
        {
            var builder = new MainWindowViewModelBuilder();
            builder.Settings.Current = new SettingsFile
            {
                PaneLayout = new PaneLayout { DetailsShare = 0.4, InactiveShare = 0.3 },
            };
            var window = Open(builder, 1280, 800);
            var open = Shares(window);

            window.Width = 1920;
            window.Height = 1080;
            window.UpdateLayout();
            var resized = Shares(window);
            window.Close();
            return (open, resized);
        });

        await Assert.That(atOpen.Details).IsEqualTo(0.4).Within(Tolerance);
        await Assert.That(atOpen.Inactive).IsEqualTo(0.3).Within(Tolerance);
        await Assert.That(afterResize.Details).IsEqualTo(0.4).Within(Tolerance);
        await Assert.That(afterResize.Inactive).IsEqualTo(0.3).Within(Tolerance);
    }

    [Test]
    public async Task NothingSaved_UsesTheDefaultProportions()
    {
        var (details, inactive) = await _session.Dispatch(() =>
        {
            var window = Open(new MainWindowViewModelBuilder(), 1280, 800);
            var result = Shares(window);
            window.Close();
            return result;
        });

        await Assert.That(details).IsEqualTo(0.27).Within(Tolerance);
        await Assert.That(inactive).IsEqualTo(0.46).Within(Tolerance);
    }

    [Test]
    public async Task DraggingTheSplitters_SavesTheNewSizes()
    {
        var (saved, shown, saves) = await _session.Dispatch(() =>
        {
            var builder = new MainWindowViewModelBuilder();
            var window = Open(builder, 1280, 800);

            Drag(window, "MainContent.DetailsSplitter", 120);
            Drag(window, "Library.ListsSplitter", -80);
            var result = (builder.Settings.Current.PaneLayout, Shares(window), builder.Settings.SaveCount);
            window.Close();
            return result;
        });

        await Assert.That(saved).IsNotNull();
        await Assert.That(saved!.DetailsShare!.Value).IsGreaterThan(0.3);
        await Assert.That(saved.InactiveShare!.Value).IsLessThan(0.43);
        await Assert.That(saved.DetailsShare!.Value).IsEqualTo(shown.Details).Within(Tolerance);
        await Assert.That(saved.InactiveShare!.Value).IsEqualTo(shown.Inactive).Within(Tolerance);
        await Assert.That(saves).IsEqualTo(2);
    }

    private static MainWindow Open(MainWindowViewModelBuilder builder, double width, double height)
    {
        var window = new MainWindow { DataContext = builder.Build(), Width = width, Height = height };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        return window;
    }

    private static (double Details, double Inactive) Shares(MainWindow window)
    {
        var main = window.GetVisualDescendants().OfType<Grid>()
            .Single(g => AutomationProperties.GetAutomationId(g) == "MainContent");
        var lists = window.GetVisualDescendants().OfType<LibraryView>().Single();
        var details = main.ColumnDefinitions[0].ActualWidth;
        var rest = main.ColumnDefinitions[2].ActualWidth;
        var inactive = lists.InactiveColumn.ActualWidth;
        var active = lists.ActiveColumn.ActualWidth;
        return (details / (details + rest), inactive / (inactive + active));
    }

    private static void Drag(MainWindow window, string automationId, double deltaX)
    {
        var splitter = window.GetVisualDescendants().OfType<GridSplitter>()
            .Single(s => AutomationProperties.GetAutomationId(s) == automationId);
        // Near the top of the splitter, away from the buttons in the middle of the list splitter.
        var start = splitter.TranslatePoint(new Point(splitter.Bounds.Width / 2, 8), window)!.Value;
        var end = start + new Point(deltaX, 0);
        window.MouseDown(start, MouseButton.Left);
        window.MouseMove(start + new Point(deltaX / 2, 0), RawInputModifiers.LeftMouseButton);
        window.MouseMove(end, RawInputModifiers.LeftMouseButton);
        window.MouseUp(end, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }
}