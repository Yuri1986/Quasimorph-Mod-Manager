using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using QMM.App.ModUpdates.Abstractions;
using QMM.App.Threading.Abstractions;
using QMM.App.Threading.Services;
using QMM.Core.Library.Models;

namespace QMM.App.ModUpdates.ViewModels;

/// <summary>
/// The mod update commands of the Mods menu, the library rows and the details panel (Pin, Unpin), with the current step for the status bar. Register
/// it as a singleton (shared state: the busy flag and the step, used by the menu, the rows and the status bar).
/// </summary>
public sealed partial class ModUpdatesViewModel : ObservableObject, IModRowUpdates, IFoundModsSyncOffer
{
    private readonly IModUpdateWorkflow _workflow;
    private readonly IModPinWorkflow _pins;
    private readonly IUiDispatcher _dispatcher;
    private readonly IElapsedProgressFactory _elapsed;
    private readonly ILogger<ModUpdatesViewModel> _logger;

    public ModUpdatesViewModel(
        IModUpdateWorkflow workflow,
        IModPinWorkflow pins,
        IUiDispatcher dispatcher,
        IElapsedProgressFactory elapsed,
        ILogger<ModUpdatesViewModel> logger)
    {
        ArgumentNullException.ThrowIfNull(workflow);
        ArgumentNullException.ThrowIfNull(pins);
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(elapsed);
        ArgumentNullException.ThrowIfNull(logger);
        _workflow = workflow;
        _pins = pins;
        _dispatcher = dispatcher;
        _elapsed = elapsed;
        _logger = logger;
        CheckCommand = new AsyncRelayCommand(() => RunAsync(progress => _workflow.CheckAsync(progress)), () => !IsBusy);
        UpdateAllCommand = new AsyncRelayCommand(() => RunAsync(progress => _workflow.UpdateAllAsync(progress)), () => !IsBusy);
        SyncAllUnknownCommand = new AsyncRelayCommand(
            () => RunAsync(progress => _workflow.SyncAllUnknownAsync(progress)),
            () => !IsBusy);
    }

    /// <inheritdoc />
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

    /// <inheritdoc />
    public Task OfferSyncAfterSetupAsync(CancellationToken cancellationToken = default) =>
        RunAsync(progress => _workflow.OfferSyncAfterSetupAsync(progress, cancellationToken));

    /// <inheritdoc />
    public Task UpdateAsync(InstalledMod mod) => RunAsync(progress => _workflow.UpdateAsync([mod], progress));

    /// <inheritdoc />
    public Task SyncAsync(InstalledMod mod) => SyncAsync([mod]);

    /// <inheritdoc />
    public Task SyncAsync(IReadOnlyList<InstalledMod> mods) => RunAsync(progress => _workflow.SyncAsync(mods, progress));

    /// <inheritdoc />
    public Task PinAsync(InstalledMod mod) => RunAsync(_ => _pins.PinAsync(mod));

    /// <inheritdoc />
    public Task UnpinAsync(InstalledMod mod) => RunAsync(progress => _pins.UnpinAsync(mod, progress));

    private async Task RunAsync(Func<IProgress<string>, Task> command)
    {
        if (IsBusy)
        {
            _logger.LogInformation("A mod update command is already running; the new one was ignored");
            return;
        }

        IsBusy = true;
        var timed = _elapsed.Start(new DispatchedProgress<string>(_dispatcher, value => Progress = string.IsNullOrEmpty(value) ? null : value));
        try
        {
            await command(timed);
        }
        finally
        {
            timed.Dispose();
            // Steps reported from other threads may still be queued; clear after them too.
            Progress = null;
            _dispatcher.Post(() => Progress = null);
            IsBusy = false;
        }
    }
}