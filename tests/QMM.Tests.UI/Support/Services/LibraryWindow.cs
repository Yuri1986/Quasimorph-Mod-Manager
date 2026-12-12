using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

using QMM.App.Shell.ViewModels;
using QMM.App.Shell.Views;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.UI.Support.Services;

/// <summary>
/// The main window showing a refreshed library over the builder's fakes. Create, use and close it inside one
/// headless dispatch.
/// </summary>
public sealed class LibraryWindow
{
    private LibraryWindow(MainWindowViewModelBuilder builder, MainWindowViewModel viewModel, MainWindow window)
    {
        Builder = builder;
        ViewModel = viewModel;
        Window = window;
    }

    public MainWindowViewModelBuilder Builder { get; }

    public MainWindowViewModel ViewModel { get; }

    public MainWindow Window { get; }

    /// <summary>
    /// Shows the existing install from the library fixture.
    /// </summary>
    public static async Task<LibraryWindow> ShowAsync(MainWindowViewModelBuilder? builder = null)
    {
        builder ??= new MainWindowViewModelBuilder();
        if (builder.LibraryLoader.Snapshot.Mods.Count == 0)
        {
            builder.UseLibrary(new LibraryFixture().ExistingInstall());
        }

        var viewModel = builder.Build();
        var window = new MainWindow { DataContext = viewModel };
        window.Show();
        await viewModel.Library.RefreshCommand.ExecuteAsync(null);
        Settle(window);
        return new LibraryWindow(builder, viewModel, window);
    }

    /// <summary>
    /// The control with <paramref name="automationId" />.
    /// </summary>
    public T Find<T>(string automationId)
        where T : Control =>
        Window.GetVisualDescendants().OfType<T>().Single(control => AutomationProperties.GetAutomationId(control) == automationId);

    /// <summary>
    /// The centre of <paramref name="control" /> in window coordinates.
    /// </summary>
    public Point CentreOf(Control control) =>
        control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), Window)
            ?? throw new InvalidOperationException("The control isn't in the window.");

    /// <summary>
    /// The folders in the order the list with <paramref name="listAutomationId" /> shows them.
    /// </summary>
    public string ShownFolders(string listAutomationId) => string.Join(
        ",",
        Find<ListBox>(listAutomationId).GetVisualDescendants()
            .OfType<ListBoxItem>()
            .Select(row => (Row: row, Id: AutomationProperties.GetAutomationId(row)))
            .Where(item => item.Id?.StartsWith("Library.Mod.", StringComparison.Ordinal) == true && item.Row.IsEffectivelyVisible)
            .OrderBy(item => CentreOf(item.Row).Y)
            .Select(item => item.Id!["Library.Mod.".Length..]));

    /// <summary>
    /// Runs pending UI work and lays the window out again.
    /// </summary>
    public static void Settle(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }
}