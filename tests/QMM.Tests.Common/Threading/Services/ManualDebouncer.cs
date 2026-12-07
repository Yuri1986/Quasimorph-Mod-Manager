using QMM.App.Threading.Abstractions;

namespace QMM.Tests.Common.Threading.Services;

/// <summary>
/// <see cref="IDebouncer" /> whose delay passes only when the test calls <see cref="Elapse" />, or never waits at all
/// with <see cref="RunsAtOnce" />.
/// </summary>
public sealed class ManualDebouncer : IDebouncer
{
    private Action? _pending;

    /// <summary>
    /// Whether <see cref="Schedule" /> runs the action at once instead of keeping it waiting.
    /// </summary>
    public bool RunsAtOnce { get; set; }

    /// <summary>
    /// Whether an action is waiting.
    /// </summary>
    public bool IsPending => _pending is not null;

    /// <summary>
    /// The delay of the last <see cref="Schedule" /> call.
    /// </summary>
    public TimeSpan? LastDelay { get; private set; }

    /// <inheritdoc />
    public void Schedule(TimeSpan delay, Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        LastDelay = delay;
        if (RunsAtOnce)
        {
            action();
            return;
        }

        _pending = action;
    }

    /// <inheritdoc />
    public bool Flush()
    {
        if (_pending is not { } action)
        {
            return false;
        }

        _pending = null;
        action();
        return true;
    }

    /// <inheritdoc />
    public void Cancel() => _pending = null;

    /// <summary>
    /// Lets the delay pass: runs the waiting action, if any.
    /// </summary>
    public void Elapse() => Flush();
}