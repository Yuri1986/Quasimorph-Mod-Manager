using QMM.App.Threading.Abstractions;

namespace QMM.Tests.Common.Threading.Services;

/// <summary>
/// <see cref="IUiDispatcher" /> that records the work handed to the UI thread. <see cref="InvokeAsync{T}" /> runs
/// the work at once with <see cref="IsOnUiThread" /> set, or, with <see cref="RunsInvokedWork" /> off, records it
/// without running it (for code whose UI work can't run in a unit test).
/// </summary>
public sealed class RecordingUiDispatcher : IUiDispatcher
{
    /// <summary>
    /// Whether <see cref="InvokeAsync{T}" /> and <see cref="InvokeAsync(Func{Task})" /> run the work. Default on.
    /// </summary>
    public bool RunsInvokedWork { get; set; } = true;

    /// <summary>
    /// How many times work was handed over with <c>InvokeAsync</c>.
    /// </summary>
    public int Invocations { get; private set; }

    /// <summary>
    /// How many times work was queued with <see cref="Post" />.
    /// </summary>
    public int Posts { get; private set; }

    /// <summary>
    /// Whether the work handed over with <c>InvokeAsync</c> is running now ("on the UI thread").
    /// </summary>
    public bool IsOnUiThread { get; private set; }

    /// <inheritdoc />
    public void Post(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        Posts++;
        action();
    }

    /// <inheritdoc />
    public void PostBackground(Action action) => Post(action);

    /// <inheritdoc />
    public async Task<T> InvokeAsync<T>(Func<Task<T>> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        Invocations++;
        if (!RunsInvokedWork)
        {
            return default!;
        }

        IsOnUiThread = true;
        try
        {
            return await action();
        }
        finally
        {
            IsOnUiThread = false;
        }
    }

    /// <inheritdoc />
    public Task InvokeAsync(Func<Task> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        return InvokeAsync(async () =>
        {
            await action();
            return true;
        });
    }
}