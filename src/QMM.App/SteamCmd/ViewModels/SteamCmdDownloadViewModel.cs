using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.SteamCmd.Models;
using QMM.App.Threading.Abstractions;
using QMM.App.Threading.Services;
using QMM.Core.AppData.Abstractions;
using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Models;

namespace QMM.App.SteamCmd.ViewModels;

/// <summary>
/// "Download SteamCMD" and "Check SteamCMD" in the first-run wizard and the Settings window. Download installs (or
/// reinstalls over) SteamCMD in the folder in the form's SteamCMD box, or the default <c>&lt;AppData&gt;/steamcmd</c>
/// when the box is empty; Check starts the SteamCMD already there to prove it runs. Both show progress, can be
/// cancelled and give the problem in words when they fail. When the form closes while one runs, it is cancelled and
/// the user is told (<see cref="StopForClosedWindowAsync" />).
/// </summary>
public sealed partial class SteamCmdDownloadViewModel : ObservableObject
{
    private readonly ISteamCmdBootstrapper _bootstrapper;
    private readonly ISteamCmdHealthChecker _healthChecker;
    private readonly IAppDataPaths _paths;
    private readonly IUiDispatcher _dispatcher;
    private readonly IDialogService _dialogs;
    private readonly ILogger<SteamCmdDownloadViewModel> _logger;
    private readonly AsyncRelayCommand _downloadCommand;
    private readonly AsyncRelayCommand _checkCommand;
    private readonly RelayCommand _cancelCommand;
    private Func<string> _folderSource = () => string.Empty;
    private CancellationTokenSource? _cancellation;
    private Task? _running;
    // The run that closing the window stopped, until StopForClosedWindowAsync has said so.
    private SteamCmdRun? _stoppedByClose;
    // Who asked the running download or check to stop first, read when it ends (review PA-A4).
    private SteamCmdCancelCause? _cancelCause;
    private int _run;
    private bool _windowClosed;

    /// <summary>
    /// Creates the view model; the form calls <see cref="Attach" /> to give it the SteamCMD box.
    /// </summary>
    public SteamCmdDownloadViewModel(
        ISteamCmdBootstrapper bootstrapper,
        ISteamCmdHealthChecker healthChecker,
        IAppDataPaths paths,
        IUiDispatcher dispatcher,
        IDialogService dialogs,
        ILogger<SteamCmdDownloadViewModel> logger)
    {
        ArgumentNullException.ThrowIfNull(bootstrapper);
        ArgumentNullException.ThrowIfNull(healthChecker);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(logger);

        _bootstrapper = bootstrapper;
        _healthChecker = healthChecker;
        _paths = paths;
        _dispatcher = dispatcher;
        _dialogs = dialogs;
        _logger = logger;
        _downloadCommand = new AsyncRelayCommand(DownloadAsync, () => !IsRunning);
        _checkCommand = new AsyncRelayCommand(CheckAsync, () => !IsRunning);
        _cancelCommand = new RelayCommand(() => RequestCancel(SteamCmdCancelCause.User), () => IsRunning);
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

    /// <summary>
    /// Called by the form's opener when the Settings window or the wizard has closed: cancels a running download or
    /// check, as Cancel does, waits until it has ended, and then tells the user that it was stopped. Does nothing
    /// visible when nothing runs, or when the run finished anyway. Never throws: a message that can't be shown is
    /// logged.
    /// </summary>
    public async Task StopForClosedWindowAsync()
    {
        _windowClosed = true;
        if (_running is not { } running)
        {
            return;
        }

        RequestCancel(SteamCmdCancelCause.WindowClosed);

        // The run's own failures are its command's business (and already shown in the form); only its end counts here.
        await running.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ContinueOnCapturedContext);

        if (_stoppedByClose is not { Operation: var operation })
        {
            return;
        }

        _stoppedByClose = null;
        try
        {
            await _dialogs.ShowMessageAsync(
                $"SteamCMD {operation} stopped",
                $"The SteamCMD {operation} was stopped because the window was closed. Start it again from Settings.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Could not say that the SteamCMD {SteamCmdOperation} was stopped", operation);
        }
    }

    private Task DownloadAsync()
    {
        var folder = CurrentFolder();
        return Track(RunAsync(new SteamCmdRun(
            "download",
            "Download cancelled.",
            () => Show(new SteamCmdBootstrapProgress(SteamCmdBootstrapStage.Downloading, null)),
            async (run, cancellationToken) =>
            {
                var result = await _bootstrapper.BootstrapAsync(
                    folder,
                    new DispatchedProgress<SteamCmdBootstrapProgress>(_dispatcher, value =>
                    {
                        // Reports from an earlier or finished run are dropped.
                        if (_run == run && IsRunning)
                        {
                            Show(value);
                        }
                    }),
                    cancellationToken);
                return result.Problem;
            },
            () =>
            {
                Status = $"SteamCMD is ready in {folder}.";

                // A closed form isn't changed any more.
                if (!_windowClosed)
                {
                    Installed?.Invoke(this, folder);
                }
            })));
    }

    private Task CheckAsync()
    {
        var folder = CurrentFolder();
        return Track(RunAsync(new SteamCmdRun(
            "check",
            "Check cancelled.",
            () =>
            {
                IsProgressIndeterminate = true;
                Status = "Starting SteamCMD; it may update itself first, which can take a few minutes...";
            },
            async (_, cancellationToken) => (await _healthChecker.CheckAsync(folder, cancellationToken)).Problem,
            () => Status = $"SteamCMD in {folder} works.")));
    }

    // Remembers the running Download or Check, so a closing form can wait for its end.
    private Task Track(Task run)
    {
        if (!run.IsCompleted)
        {
            _running = run;
        }

        return run;
    }

    // The scaffolding of Download and Check: one run at a time, cancellable, its problem or success shown at the end.
    // A run stopped because the form closed is remembered for StopForClosedWindowAsync, which says so.
    private async Task RunAsync(SteamCmdRun steamCmdRun)
    {
        var run = ++_run;
        using var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        _cancelCause = null;
        IsRunning = true;
        HasFailed = false;
        steamCmdRun.ShowStart();
        try
        {
            if (await steamCmdRun.Work(run, cancellation.Token) is { } problem)
            {
                HasFailed = true;
                Status = problem.FullText;
            }
            else
            {
                steamCmdRun.Succeeded();
            }
        }
        catch (OperationCanceledException)
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("SteamCMD {SteamCmdOperation} cancelled", steamCmdRun.Operation);
            }

            Status = steamCmdRun.CancelledText;
            if (_cancelCause == SteamCmdCancelCause.WindowClosed)
            {
                _stoppedByClose = steamCmdRun;
            }
        }
        finally
        {
            _cancellation = null;
            _running = null;
            IsRunning = false;
            IsProgressIndeterminate = false;
            ProgressPercent = 0;
        }
    }

    private void RequestCancel(SteamCmdCancelCause cause)
    {
        if (_cancellation is not { } cancellation)
        {
            return;
        }

        _cancelCause ??= cause;
        cancellation.Cancel();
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
    /// Download or Check, as <see cref="RunAsync" /> runs it.
    /// </summary>
    /// <param name="Operation">"download" or "check", for the log and the message after a close.</param>
    /// <param name="CancelledText">The status after Cancel.</param>
    /// <param name="ShowStart">Shows the first status.</param>
    /// <param name="Work">Does the work for the given run number; returns its problem, or <see langword="null" />.</param>
    /// <param name="Succeeded">Shows the success.</param>
    private sealed record SteamCmdRun(
        string Operation,
        string CancelledText,
        Action ShowStart,
        Func<int, CancellationToken, Task<SteamCmdProblem?>> Work,
        Action Succeeded);
}