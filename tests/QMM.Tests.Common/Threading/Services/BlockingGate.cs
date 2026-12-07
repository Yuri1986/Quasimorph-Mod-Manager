namespace QMM.Tests.Common.Threading.Services;

/// <summary>
/// Tells work that runs on the caller's thread from work moved to the thread pool. The work under test calls
/// <see cref="Wait" /> (from a fake file system hook or a substitute, for example), which blocks until the gate opens;
/// <see cref="ReturnsWhileClosedAsync" /> then shows whether the call handed back its task while the work was blocked.
/// </summary>
public sealed class BlockingGate : IDisposable
{
    private static readonly TimeSpan ReturnTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan WaitLimit = TimeSpan.FromSeconds(30);

    private readonly ManualResetEventSlim _open = new();
    private int _waits;

    /// <summary>
    /// How many times the work reached <see cref="Wait" />.
    /// </summary>
    public int Waits => Volatile.Read(ref _waits);

    /// <summary>
    /// Blocks until the gate opens (at most 30 seconds, so a broken test can't hang the run).
    /// </summary>
    public void Wait()
    {
        // The work under test runs on pool threads, maybe several at once.
        Interlocked.Increment(ref _waits);
        _open.Wait(WaitLimit);
    }

    /// <summary>
    /// Starts <paramref name="call" /> with the gate closed, opens the gate once the call has returned its task (or
    /// after five seconds), then awaits that task, so its exception reaches the test.
    /// </summary>
    /// <returns>Whether the call returned while the gate was still closed.</returns>
    public async Task<bool> ReturnsWhileClosedAsync(Func<Task> call)
    {
        ArgumentNullException.ThrowIfNull(call);
        var calling = Task.Factory.StartNew(call, CancellationToken.None, TaskCreationOptions.DenyChildAttach, TaskScheduler.Default);
        var returned = await Task.WhenAny(calling, Task.Delay(ReturnTimeout)) == calling;
        _open.Set();
        await await calling;
        return returned;
    }

    /// <inheritdoc />
    public void Dispose() => _open.Dispose();
}