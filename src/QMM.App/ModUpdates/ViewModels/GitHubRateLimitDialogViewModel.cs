using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using QMM.App.Dialogs.ViewModels;
using QMM.App.Threading.Abstractions;

namespace QMM.App.ModUpdates.ViewModels;

/// <summary>
/// The prompt shown when GitHub's rate limit runs out during a mod update check (spec "Mod updates", Check details).
/// "Wait (mm:ss)" counts down to the reset; its result is <see langword="true" /> for Wait or when the countdown runs
/// out, <see langword="false" /> for "Stop now" or a closed dialog.
/// </summary>
public sealed partial class GitHubRateLimitDialogViewModel : DialogViewModel<bool>, IDisposable
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromSeconds(1);

    private readonly DateTimeOffset _resetAt;
    private readonly TimeProvider _time;
    private readonly ITimer _timer;
    private bool _closed;

    /// <summary>
    /// Creates the prompt and starts the countdown to <paramref name="resetAt" />.
    /// </summary>
    public GitHubRateLimitDialogViewModel(DateTimeOffset resetAt, TimeProvider time, IUiDispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(dispatcher);
        _resetAt = resetAt;
        _time = time;
        var localReset = TimeZoneInfo.ConvertTime(resetAt, time.LocalTimeZone);
        Message = string.Create(
            CultureInfo.CurrentCulture,
            $"GitHub's rate limit is used up, so the remaining GitHub mods can't be checked until it resets at {localReset:HH:mm}. Wait, and the check goes on by itself; or stop now and check again later. A GitHub token in Settings raises the limit.");
        WaitCommand = new RelayCommand(() => Finish(true));
        StopCommand = new RelayCommand(() => Finish(false));
        WaitText = FormatWait(resetAt - time.GetUtcNow());
        _timer = time.CreateTimer(_ => dispatcher.Post(Update), null, TickInterval, TickInterval);
    }

    /// <inheritdoc />
    public override string Title => "GitHub rate limit";

    /// <summary>
    /// The explanation.
    /// </summary>
    public string Message { get; }

    /// <summary>
    /// The Wait button's text with the time left, "Wait (mm:ss)".
    /// </summary>
    [ObservableProperty]
    public partial string WaitText { get; private set; } = string.Empty;

    /// <summary>
    /// Waits for the reset (the dialog closes; the wait goes on in the background).
    /// </summary>
    public IRelayCommand WaitCommand { get; }

    /// <summary>
    /// Stops the remaining GitHub checks.
    /// </summary>
    public IRelayCommand StopCommand { get; }

    /// <summary>
    /// Stops the countdown.
    /// </summary>
    public void Dispose() => _timer.Dispose();

    private void Update()
    {
        if (_closed)
        {
            return;
        }

        var left = _resetAt - _time.GetUtcNow();
        if (left <= TimeSpan.Zero)
        {
            Finish(true);
            return;
        }

        WaitText = FormatWait(left);
    }

    private static string FormatWait(TimeSpan left)
    {
        var seconds = Math.Max(0, (long)Math.Ceiling(left.TotalSeconds));
        return string.Create(CultureInfo.InvariantCulture, $"Wait ({seconds / 60:00}:{seconds % 60:00})");
    }

    private void Finish(bool wait)
    {
        if (_closed)
        {
            return;
        }

        _closed = true;
        _timer.Dispose();
        Close(wait);
    }
}