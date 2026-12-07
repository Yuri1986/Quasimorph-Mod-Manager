using QMM.App.ModLists.ViewModels;
using QMM.App.Startup.Abstractions;

namespace QMM.App.Startup.Services;

/// <summary>
/// The startup step that reads the saved mod lists (<see cref="ModListMenuViewModel.LoadAsync" />).
/// </summary>
public sealed class ModListsStartupStep : IStartupStep
{
    private readonly ModListMenuViewModel _modLists;

    public ModListsStartupStep(ModListMenuViewModel modLists)
    {
        ArgumentNullException.ThrowIfNull(modLists);
        _modLists = modLists;
    }

    /// <inheritdoc />
    public string Name => "mod lists";

    /// <inheritdoc />
    public bool RunsAfterFirstRunWizard => false;

    /// <inheritdoc />
    public Task RunAsync(CancellationToken cancellationToken = default) => _modLists.LoadAsync(cancellationToken);
}