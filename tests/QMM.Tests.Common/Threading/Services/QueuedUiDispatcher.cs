using QMM.App.Threading.Abstractions;

namespace QMM.Tests.Common.Threading.Services;

/// <summary>
/// <see cref="IUiDispatcher" /> that keeps posted work queued until the test calls <see cref="RunQueued" />, so a test
/// can tell work that went through the dispatcher from work done at once. <c>InvokeAsync</c> runs the work at once.
/// </summary>
public sealed class QueuedUiDispatcher : IUiDispatcher
{
    private readonly Queue<Action> _queued = new();

    /// <summary>
    /// How many posted actions wait.
    /// </summary>
    public int QueuedCount => _queued.Count;

    /// <inheritdoc />
    public void Post(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        _queued.Enqueue(action);
    }

    /// <inheritdoc />
    public void PostBackground(Action action) => Post(action);

    /// <inheritdoc />
    public Task<T> InvokeAsync<T>(Func<Task<T>> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        return action();
    }

    /// <inheritdoc />
    public Task InvokeAsync(Func<Task> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        return action();
    }

    /// <summary>
    /// Runs the queued actions, oldest first, including those they post.
    /// </summary>
    public void RunQueued()
    {
        while (_queued.TryDequeue(out var action))
        {
            action();
        }
    }
}