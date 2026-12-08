using Microsoft.Extensions.Logging.Abstractions;

using QMM.App.Library.Models;
using QMM.App.ModLists.Services;
using QMM.Core.Library.Models;
using QMM.Core.ModLists.Models;
using QMM.Tests.Common.ModLists.Services;
using QMM.Tests.Common.Threading.Services;
using QMM.Tests.Unit.Library;

namespace QMM.Tests.Unit.ModLists.WhenTrackingCurrentList;

/// <summary>
/// A started <see cref="CurrentListTracker" /> over a real staged load order and editor, and a mod-list session whose
/// current list is "Main" (A, B).
/// </summary>
public abstract class CurrentListTrackerTestBase : StagedOrderEditorTestBase, IDisposable
{
    private readonly FakeModListStore _store = new();

    protected CurrentListTrackerTestBase()
    {
        _store.Document = new ModListsDocument("Main", [new ModList("Main", [new ModListEntry("A"), new ModListEntry("B")])]);
        Session = new ModListSession(_store, NullLogger<ModListSession>.Instance);
        ListTracker = new CurrentListTracker(Staged, Session, Editor, Dispatcher, NullLogger<CurrentListTracker>.Instance);
    }

    protected ModListSession Session { get; }

    protected CurrentListTracker ListTracker { get; }

    protected QueuedUiDispatcher Dispatcher { get; } = new();

    public void Dispose()
    {
        ListTracker.Dispose();
        Session.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Loads the lists, scans with <paramref name="installed" /> and starts the tracker.
    /// </summary>
    protected async Task StartAsync(ModLoadOrder saved, params string[] installed)
    {
        await Session.LoadAsync();
        Load(saved, installed);
        ListTracker.Start();
    }

    /// <summary>
    /// A rescan that finds <paramref name="installed" /> and reads <paramref name="saved" /> from the file.
    /// </summary>
    protected void Rescan(ModLoadOrder saved, params string[] installed)
    {
        ModPrefs.Current = saved;
        Staged.Reset(saved, installed, StagedEdits.Keep);
    }
}