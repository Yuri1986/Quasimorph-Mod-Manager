using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.ViewModels;
using QMM.App.Threading.Abstractions;
using QMM.App.Threading.Services;
using QMM.Core.Operations.Abstractions;
using QMM.Core.SelfUpdate.Models;

namespace QMM.App.SelfUpdate.ViewModels;

/// <summary>
/// The QMM update prompt (spec "QMM self-update"): the new and the running version, the release notes, "Update now" and
/// "Later". "Update now" is disabled with a tooltip while another operation runs. After "Update now" the dialog shows
/// the download's progress with Cancel; a failure stays in the dialog, so the user can try again or close it. The result
/// is what "Update now" did, or <see langword="null" /> for "Later" or a closed dialog.
/// </summary>
public sealed partial class SelfUpdateDialogViewModel : DialogViewModel<SelfUpdateOutcome?>, IDisposable
{
    /// <summary>
    /// The text shown when the release has no notes.
    /// </summary>
    public const string NoNotesText = "This release has no release notes.";

    /// <summary>
    /// The note shown for copies Velopack didn't install.
    /// </summary>
    public const string ManualCopyText =
        "This copy of QMM wasn't installed with its installer, so it can't update itself. \"Update now\" opens the release page: download the new version there and replace this copy with it. Your settings and mods stay as they are.";

    private readonly Func<IProgress<int>, CancellationToken, Task<SelfUpdateOutcome>> _update;
    private readonly IOperationTracker _tracker;
    private readonly IUiDispatcher _dispatcher;
    private readonly ILogger<SelfUpdateDialogViewModel> _logger;
    private CancellationTokenSource? _cancellation;
    private bool _disposed;

    /// <summary>
    /// Creates the prompt for <paramref name="offer" />.
    /// </summary>
    /// <param name="offer">The newer version.</param>
    /// <param name="update">Runs "Update now" with a progress sink (percent) and a cancellation token.</param>
    /// <param name="tracker">The running operations, which block "Update now".</param>
    /// <param name="dispatcher">Brings progress and tracker changes to the UI thread.</param>
    /// <param name="logger">Logs a failed update.</param>
    public SelfUpdateDialogViewModel(
        SelfUpdateOffer offer,
        Func<IProgress<int>, CancellationToken, Task<SelfUpdateOutcome>> update,
        IOperationTracker tracker,
        IUiDispatcher dispatcher,
        ILogger<SelfUpdateDialogViewModel> logger)
    {
        ArgumentNullException.ThrowIfNull(offer);
        ArgumentNullException.ThrowIfNull(update);
        ArgumentNullException.ThrowIfNull(tracker);
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(logger);
        Offer = offer;
        _update = update;
        _tracker = tracker;
        _dispatcher = dispatcher;
        _logger = logger;
        Heading = string.Create(CultureInfo.CurrentCulture, $"QMM {offer.NewVersion} is available (you have {offer.CurrentVersion}).");
        ReleaseNotes = offer.ReleaseNotes?.Trim() ?? NoNotesText;
        UpdateNowCommand = new AsyncRelayCommand(UpdateNowAsync, () => !IsUpdating && !IsBlocked);
        LaterCommand = new RelayCommand(() => Close(null), () => !IsUpdating);
        CancelCommand = new RelayCommand(() => _cancellation?.Cancel(), () => IsUpdating);
        _tracker.Changed += OnTrackerChanged;
        RefreshBlocked();
    }

    /// <inheritdoc />
    public override string Title => "QMM update";

    /// <summary>
    /// The offer shown.
    /// </summary>
    public SelfUpdateOffer Offer { get; }

    /// <summary>
    /// "QMM 0.1.1 is available (you have 0.1.0)."
    /// </summary>
    public string Heading { get; }

    /// <summary>
    /// The release notes, as GitHub stores them (Markdown or plain text).
    /// </summary>
    public string ReleaseNotes { get; }

    /// <summary>
    /// Whether <see cref="ManualCopyText" /> is shown (the copy only gets the release page).
    /// </summary>
    public bool IsManualCopy => !Offer.UpdatesInPlace;

    /// <summary>
    /// Whether another operation blocks "Update now".
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(UpdateNowCommand))]
    public partial bool IsBlocked { get; private set; }

    /// <summary>
    /// The tooltip of "Update now": why it is disabled, or what it does.
    /// </summary>
    [ObservableProperty]
    public partial string UpdateNowTip { get; private set; } = string.Empty;

    /// <summary>
    /// Whether "Update now" is running (the progress bar and Cancel show).
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(UpdateNowCommand), nameof(LaterCommand), nameof(CancelCommand))]
    public partial bool IsUpdating { get; private set; }

    /// <summary>
    /// The download's progress in percent.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ProgressText))]
    public partial int Progress { get; private set; }

    /// <summary>
    /// "Downloading QMM 0.1.1: 42 %".
    /// </summary>
    public string ProgressText => string.Create(CultureInfo.CurrentCulture, $"Downloading QMM {Offer.NewVersion}: {Progress} %");

    /// <summary>
    /// Why the last "Update now" failed, or <see langword="null" />.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string? Error { get; private set; }

    /// <summary>
    /// Whether <see cref="Error" /> is shown.
    /// </summary>
    public bool HasError => Error is not null;

    /// <summary>
    /// Updates (a Velopack install) or opens the release page (any other copy).
    /// </summary>
    public IAsyncRelayCommand UpdateNowCommand { get; }

    /// <summary>
    /// Closes the prompt; the next startup asks again.
    /// </summary>
    public IRelayCommand LaterCommand { get; }

    /// <summary>
    /// Cancels the download.
    /// </summary>
    public IRelayCommand CancelCommand { get; }

    /// <summary>
    /// Stops watching the operations and cancels a running download.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _tracker.Changed -= OnTrackerChanged;
        _cancellation?.Cancel();
    }

    private async Task UpdateNowAsync()
    {
        Error = null;
        Progress = 0;
        IsUpdating = true;
        using var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        try
        {
            var outcome = await _update(new DispatchedProgress<int>(_dispatcher, value => Progress = Math.Clamp(value, 0, 100)), cancellation.Token);
            Close(outcome);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("The QMM update download was cancelled");
            Error = "The download was cancelled. Nothing was changed.";
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Couldn't update QMM to {NewVersion}", Offer.NewVersion);
            Error = $"The update failed: {exception.Message}";
        }
        finally
        {
            _cancellation = null;
            IsUpdating = false;
            RefreshBlocked();
        }
    }

    private void OnTrackerChanged(object? sender, EventArgs e) => _dispatcher.Post(RefreshBlocked);

    // QMM's own update marks itself as running too; only other operations block the button.
    private void RefreshBlocked()
    {
        if (_disposed)
        {
            return;
        }

        var running = _tracker.Running;
        IsBlocked = !IsUpdating && running.Count > 0;
        UpdateNowTip = IsBlocked
            ? $"Wait until \"{running[0]}\" has finished: QMM doesn't update itself while another operation runs."
            : Offer.UpdatesInPlace
                ? "Download the update, then restart QMM to apply it"
                : "Open the release page in your browser";
    }
}