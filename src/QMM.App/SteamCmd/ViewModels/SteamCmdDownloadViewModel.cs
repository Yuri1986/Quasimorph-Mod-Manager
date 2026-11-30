using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using QMM.App.Threading.Abstractions;
using QMM.Core.AppData.Abstractions;
using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Models;

namespace QMM.App.SteamCmd.ViewModels;

/// <summary>
/// "Download SteamCMD" and "Check SteamCMD" in the first-run wizard and the Settings window. Download installs (or
/// reinstalls over) SteamCMD in the folder in the form's SteamCMD box, or the default <c>&lt;AppData&gt;/steamcmd</c>
/// when the box is empty; Check starts the SteamCMD already there to prove it runs. Both show progress, can be
/// cancelled and give the problem in words when they fail.
/// </summary>
public sealed partial class SteamCmdDownloadViewModel : ObservableObject
{
    private readonly ISteamCmdBootstrapper _bootstrapper;
    private readonly ISteamCmdHealthChecker _healthChecker;
    private readonly IAppDataPaths _paths;
    private readonly IUiDispatcher _dispatcher;
    private readonly ILogger<SteamCmdDownloadViewModel> _logger;
    private readonly AsyncRelayCommand _downloadCommand;
    private readonly AsyncRelayCommand _checkCommand;
    private readonly RelayCommand _cancelCommand;
    private Func<string> _folderSource = () => string.Empty;
    private CancellationTokenSource? _cancellation;
    private int _run;

    /// <summary>
    /// Creates the view model; the form calls <see cref="Attach" /> to give it the SteamCMD box.
    /// </summary>
    public SteamCmdDownloadViewModel(
        ISteamCmdBootstrapper bootstrapper,
        ISteamCmdHealthChecker healthChecker,
        IAppDataPaths paths,
        IUiDispatcher dispatcher,
        ILogger<SteamCmdDownloadViewModel> logger)
    {
        ArgumentNullException.ThrowIfNull(bootstrapper);
        ArgumentNullException.ThrowIfNull(healthChecker);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(logger);

        _bootstrapper = bootstrapper;
        _healthChecker = healthChecker;
        _paths = paths;
        _dispatcher = dispatcher;
        _logger = logger;
        _downloadCommand = new AsyncRelayCommand(DownloadAsync, () => !IsRunning);
        _checkCommand = new AsyncRelayCommand(CheckAsync, () => !IsRunning);
        _cancelCommand = new RelayCommand(() => _cancellation?.Cancel(), () => IsRunning);
    }

    /// <summary>
    /// Raised on the UI thread with the folder once SteamCMD is installed there.
    /// </summary>
    public event EventHandler<string>? Installed;

    /// <summary>
    /// "Download SteamCMD".
    /// </summary>
    public IAsyncRelayCommand DownloadCommand => _downloadCommand;

    /// <summary>
    /// "Check SteamCMD": starts the SteamCMD in the folder to see that it runs.
    /// </summary>
    public IAsyncRelayCommand CheckCommand => _checkCommand;

    /// <summary>
    /// Stops a running download or check.
    /// </summary>
    public IRelayCommand CancelCommand => _cancelCommand;

    /// <summary>
    /// Whether a download or check is running.
    /// </summary>
    public bool IsRunning
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                _downloadCommand.NotifyCanExecuteChanged();
                _checkCommand.NotifyCanExecuteChanged();
                _cancelCommand.NotifyCanExecuteChanged();
            }
        }
    }

    /// <summary>
    /// How far the current stage is, 0 to 100.
    /// </summary>
    [ObservableProperty]
    public partial double ProgressPercent { get; private set; }

    /// <summary>
    /// Whether the current stage's progress is unknown.
    /// </summary>
    [ObservableProperty]
    public partial bool IsProgressIndeterminate { get; private set; }

    /// <summary>
    /// What is happening, what happened, or why it failed; <see langword="null" /> before the first download or check.
    /// </summary>
    public string? Status
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(HasStatus));
            }
        }
    }

    /// <summary>
    /// Whether <see cref="Status" /> is shown.
    /// </summary>
    public bool HasStatus => Status is not null;

    /// <summary>
    /// Whether the last download or check failed.
    /// </summary>
    [ObservableProperty]
    public partial bool HasFailed { get; private set; }

    /// <summary>
    /// Connects the view model to the form's SteamCMD box.
    /// </summary>
    /// <param name="folderSource">Returns the text in the SteamCMD box.</param>
    public void Attach(Func<string> folderSource)
    {
        ArgumentNullException.ThrowIfNull(folderSource);
        _folderSource = folderSource;
    }

    private async Task DownloadAsync()
    {
        var folder = CurrentFolder();
        var run = ++_run;
        using var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        IsRunning = true;
        HasFailed = false;
        Show(new SteamCmdBootstrapProgress(SteamCmdBootstrapStage.Downloading, null));
        try
        {
            var result = await _bootstrapper.BootstrapAsync(
                folder,
                new DispatchedProgress(this, run),
                cancellation.Token);
            if (result.Problem is { } problem)
            {
                HasFailed = true;
                Status = problem.FullText;
            }
            else
            {
                Status = $"SteamCMD is ready in {folder}.";
                Installed?.Invoke(this, folder);
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("SteamCMD download cancelled");
            Status = "Download cancelled.";
        }
        finally
        {
            _cancellation = null;
            IsRunning = false;
            IsProgressIndeterminate = false;
            ProgressPercent = 0;
        }
    }

    private async Task CheckAsync()
    {
        var folder = CurrentFolder();
        ++_run;
        using var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        IsRunning = true;
        HasFailed = false;
        IsProgressIndeterminate = true;
        Status = "Starting SteamCMD; it may update itself first, which can take a few minutes...";
        try
        {
            var result = await _healthChecker.CheckAsync(folder, cancellation.Token);
            if (result.Problem is { } problem)
            {
                HasFailed = true;
                Status = problem.FullText;
            }
            else
            {
                Status = $"SteamCMD in {folder} works.";
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("SteamCMD check cancelled");
            Status = "Check cancelled.";
        }
        finally
        {
            _cancellation = null;
            IsRunning = false;
            IsProgressIndeterminate = false;
            ProgressPercent = 0;
        }
    }

    private string CurrentFolder()
    {
        var text = _folderSource().Trim();
        return text.Length > 0 ? text : _paths.SteamCmdFolder;
    }

    private void Show(SteamCmdBootstrapProgress progress)
    {
        Status = progress.Stage switch
        {
            SteamCmdBootstrapStage.Downloading => "Downloading SteamCMD...",
            SteamCmdBootstrapStage.Verifying => "Checking the download...",
            SteamCmdBootstrapStage.Extracting => "Extracting SteamCMD...",
            _ => "SteamCMD is updating itself; this can take a few minutes...",
        };
        IsProgressIndeterminate = progress.Fraction is null;
        ProgressPercent = (progress.Fraction ?? 0) * 100;
    }

    /// <summary>
    /// Moves the bootstrapper's progress to the UI thread and drops reports from an earlier or finished run.
    /// </summary>
    private sealed class DispatchedProgress(SteamCmdDownloadViewModel owner, int run) : IProgress<SteamCmdBootstrapProgress>
    {
        public void Report(SteamCmdBootstrapProgress value) =>
            owner._dispatcher.Post(() =>
            {
                if (owner._run == run && owner.IsRunning)
                {
                    owner.Show(value);
                }
            });
    }
}