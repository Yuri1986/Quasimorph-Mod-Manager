using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.Tests.Common.Library.Services;

/// <summary>
/// An <see cref="ILibraryLoader" /> whose every scan keeps running until the test completes it through
/// <see cref="Loads" />, so a test decides when each scan ends without waiting.
/// </summary>
public sealed class ScriptedLibraryLoader : ILibraryLoader
{
    private readonly Lock _lock = new();
    private readonly List<ScriptedLoad> _loads = [];
    private readonly List<(int Index, TaskCompletionSource<ScriptedLoad> Source)> _waiters = [];

    /// <summary>
    /// The scans started so far, oldest first.
    /// </summary>
    public IReadOnlyList<ScriptedLoad> Loads
    {
        get
        {
            lock (_lock)
            {
                return [.. _loads];
            }
        }
    }

    /// <summary>
    /// How many scans are running now (started and not finished).
    /// </summary>
    public int RunningCount => Loads.Count(load => !load.IsFinished);

    /// <summary>
    /// The most scans that were running at the same time.
    /// </summary>
    public int MostRunningAtOnce { get; private set; }

    /// <inheritdoc />
    public Task<LibrarySnapshot> LoadAsync(CancellationToken cancellationToken = default)
    {
        var load = new ScriptedLoad(cancellationToken);
        lock (_lock)
        {
            _loads.Add(load);
            MostRunningAtOnce = Math.Max(MostRunningAtOnce, _loads.Count(started => !started.IsFinished));
            foreach (var waiter in _waiters.Where(waiter => waiter.Index < _loads.Count).ToList())
            {
                _waiters.Remove(waiter);
                waiter.Source.SetResult(_loads[waiter.Index]);
            }
        }

        return load.Task;
    }

    /// <summary>
    /// Completes once the scan with the zero-based <paramref name="index" /> has started (at once if it has). The
    /// caller continues asynchronously, never inside the scanning code's call to <see cref="LoadAsync" />.
    /// </summary>
    public Task<ScriptedLoad> StartedAsync(int index)
    {
        lock (_lock)
        {
            if (index < _loads.Count)
            {
                return Task.FromResult(_loads[index]);
            }

            var source = new TaskCompletionSource<ScriptedLoad>(TaskCreationOptions.RunContinuationsAsynchronously);
            _waiters.Add((index, source));
            return source.Task;
        }
    }
}