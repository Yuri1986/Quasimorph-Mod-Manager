using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using QMM.App.ModUpdates.Abstractions;
using QMM.App.Threading.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.App.ModUpdates.ViewModels;

/// <summary>
/// The mod update commands of the Mods menu and the library rows, with the current step for the status bar. Register
/// it as a singleton (shared state: the busy flag and the step, used by the menu, the rows and the status bar).
/// </summary>
public sealed partial class ModUpdatesViewModel : ObservableObject
{
    private readonly IModUpdateWorkflow _workflow;
    private readonly IUiDispatcher _dispatcher;

    public ModUpdatesViewModel(IModUpdateWorkflow workflow, IUiDispatcher dispatcher)
    {
        _workflow = workflow;
        _dispatcher = dispatcher;
        CheckCommand = new AsyncRelayCommand(() => RunAsync(progress => _workflow.CheckAsync(progress)), () => !IsBusy);
        UpdateAllCommand = new AsyncRelayCommand(() => RunAsync(progress => _workflow.UpdateAllAsync(progress)), () => !IsBusy);
        SyncAllUnknownCommand = new AsyncRelayCommand(
            () => RunAsync(progress => _workflow.SyncAllUnknownAsync(progress)),
            () => !IsBusy);
    }

    /// <summary>
    /// Whether an update command is running.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CheckCommand), nameof(UpdateAllCommand), nameof(SyncAllUnknownCommand))]
    public partial bool IsBusy { get; private set; }

    /// <summary>
    /// The current step ("Downloading 2 Workshop items with SteamCMD"), or <see langword="null" />.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProgress))]
    public partial string? Progress { get; private set; }

    /// <summary>
    /// Whether <see cref="Progress" /> is shown.
    /// </summary>
    public bool HasProgress => !string.IsNullOrEmpty(Progress);

    /// <summary>
    /// Mods → Check for mod updates (the Check for mod updates operation).
    /// </summary>
    public IAsyncRelayCommand CheckCommand { get; }

    /// <summary>
    /// Mods → Update all (the Update operation).
    /// </summary>
    public IAsyncRelayCommand UpdateAllCommand { get; }

    /// <summary>
    /// Mods → Sync all unknown (the Sync unknown operation).
    /// </summary>
    public IAsyncRelayCommand SyncAllUnknownCommand { get; }

    /// <summary>
    /// The startup check (spec "Startup sequence", step 3).
    /// </summary>
    public Task CheckOnStartupAsync(CancellationToken cancellationToken = default) =>
        RunAsync(progress => _workflow.CheckOnStartupAsync(progress, cancellationToken));

    /// <summary>
    /// A library row's Update.
    /// </summary>
    public Task UpdateAsync(InstalledMod mod) => RunAsync(progress => _workflow.UpdateAsync([mod], progress));

    /// <summary>
    /// A library row's Sync.
    /// </summary>
    public Task SyncAsync(InstalledMod mod) => SyncAsync([mod]);

    /// <summary>
    /// The library's Sync for the selected rows: the mods are synced together.
    /// </summary>
    public Task SyncAsync(IReadOnlyList<InstalledMod> mods) => RunAsync(progress => _workflow.SyncAsync(mods, progress));

    private async Task RunAsync(Func<IProgress<string>, Task> command)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        try
        {
            await command(new DispatchedProgress(this));
        }
        finally
        {
            // Steps reported from other threads may still be queued; clear after them too.
            Progress = null;
            _dispatcher.Post(() => Progress = null);
            IsBusy = false;
        }
    }

    /// <summary>
    /// Shows each step on the UI thread; an empty step clears it.
    /// </summary>
    private sealed class DispatchedProgress(ModUpdatesViewModel owner) : IProgress<string>
    {
        public void Report(string value) =>
            owner._dispatcher.Post(() => owner.Progress = string.IsNullOrEmpty(value) ? null : value);
    }
}