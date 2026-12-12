using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

using QMM.App.Queue.Views;
using QMM.Core.Library.Models;
using QMM.Core.Queue.Models;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Shell.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.UI.Queue.WhenDoubleClickingAnEntry;

/// <summary>
/// Spec "Download queue": double-clicking an entry opens its page; the entry is the one clicked, not the selected one,
/// and a double-click beside the entries opens nothing.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldOpenTheClickedEntry
{
    private readonly HeadlessSession _session;

    public ShouldOpenTheClickedEntry(HeadlessSession session)
    {
        _session = session;
    }

    private static QueueEntry Entry(ulong id, string title) =>
        new(new WorkshopModSource(id), title, null, FakeClock.DefaultStart, null);

    [Test]
    public async Task NotTheSelectedOne()
    {
        var opened = await DoubleClickAsync(list =>
        {
            var entry = list.GetVisualDescendants()
                .OfType<Control>()
                .Single(control => AutomationProperties.GetAutomationId(control) == "Queue.Entry.3781456854");
            return entry.TranslatePoint(new Point(6, entry.Bounds.Height / 2), list)!.Value;
        });

        await Assert.That(opened).IsEquivalentTo([3781456854UL]);
    }

    [Test]
    public async Task AndNothingBesideTheEntries()
    {
        // The list has three columns and two entries, so its bottom right corner is beside them.
        var opened = await DoubleClickAsync(list => new Point(list.Bounds.Width - 4, list.Bounds.Height - 4));

        await Assert.That(opened).IsEmpty();
    }

    // Selects the first entry, double-clicks the point of the queue list that target picks (in the list's coordinates),
    // and returns the Workshop items opened.
    private Task<List<ulong>> DoubleClickAsync(Func<ListBox, Point> target) => _session.Dispatch(async () =>
    {
        var builder = new MainWindowViewModelBuilder();
        builder.Queue.With(Entry(3348894966, "Double Backpack Size"), Entry(3781456854, "Upgradeable Backpacks"));
        var viewModel = builder.Build();
        await viewModel.Queue.LoadAsync();
        var window = new Window { Width = 900, Height = 400, Content = new DownloadQueueView { DataContext = viewModel.Queue } };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        viewModel.Queue.SelectedEntry = viewModel.Queue.Entries[0];
        Dispatcher.UIThread.RunJobs();

        var list = window.GetVisualDescendants().OfType<ListBox>().Single(box => box.Name == "QueueList");
        var point = list.TranslatePoint(target(list), window)!.Value;
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        var items = builder.Browser.Items.ToList();
        window.Close();
        return items;
    });
}