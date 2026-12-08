using QMM.App.ModLists.Abstractions;
using QMM.App.ModLists.ViewModels;
using QMM.App.Startup.Abstractions;

namespace QMM.App.Startup.Services;

/// <summary>
/// The startup step that reads the saved mod lists (<see cref="ModListMenuViewModel.LoadAsync" />) and starts keeping
/// the current list in step with the library (<see cref="ICurrentListTracker" />).
/// </summary>
public sealed class ModListsStartupStep : IStartupStep
{
    private readonly ModListMenuViewModel _modLists;
    private readonly ICurrentListTracker _tracker;

    public ModListsStartupStep(ModListMenuViewModel modLists, ICurrentListTracker tracker)
    {
        ArgumentNullException.ThrowIfNull(modLists);
        ArgumentNullException.ThrowIfNull(tracker);
        _modLists = modLists;
        _tracker = tracker;
    }

    /// <inheritdoc />
    public string Name => "mod lists";

    /// <inheritdoc />
    public bool RunsAfterFirstRunWizard => false;

    /// <inheritdoc />
    public Task RunAsync(CancellationToken cancellationToken = default)
    {
        _tracker.Start();
        return _modLists.LoadAsync(cancellationToken);
    }
}