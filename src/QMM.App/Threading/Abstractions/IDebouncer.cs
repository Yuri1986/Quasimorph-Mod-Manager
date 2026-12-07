namespace QMM.App.Threading.Abstractions;

/// <summary>
/// Runs an action once calls have paused, for example a validation once typing stops. Used on the UI thread; the action
/// runs there too. Each owner has its own debouncer.
/// </summary>
public interface IDebouncer
{
    /// <summary>
    /// Runs <paramref name="action" /> once <paramref name="delay" /> has passed without another call, in place of any
    /// action still waiting.
    /// </summary>
    void Schedule(TimeSpan delay, Action action);

    /// <summary>
    /// Runs the waiting action now, if there is one.
    /// </summary>
    /// <returns>Whether an action ran.</returns>
    bool Flush();

    /// <summary>
    /// Drops the waiting action, if there is one.
    /// </summary>
    void Cancel();
}