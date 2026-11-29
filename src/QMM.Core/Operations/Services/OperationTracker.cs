using QMM.Core.Operations.Abstractions;

namespace QMM.Core.Operations.Services;

/// <summary>
/// <see cref="IOperationTracker" /> that keeps the running operations in memory. Register it as a singleton (shared
/// state).
/// </summary>
public sealed class OperationTracker : IOperationTracker
{
    private readonly Lock _lock = new();
    private readonly List<RunningOperation> _running = [];

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public bool IsBusy
    {
        get
        {
            lock (_lock)
            {
                return _running.Count > 0;
            }
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Running
    {
        get
        {
            lock (_lock)
            {
                return [.. _running.Select(operation => operation.Name)];
            }
        }
    }

    /// <inheritdoc />
    public IDisposable Begin(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var operation = new RunningOperation(this, name);
        lock (_lock)
        {
            _running.Add(operation);
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return operation;
    }

    private void End(RunningOperation operation)
    {
        lock (_lock)
        {
            if (!_running.Remove(operation))
            {
                return;
            }
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    // The handle Begin returns; only this class creates or ends it.
    private sealed class RunningOperation(OperationTracker tracker, string name) : IDisposable
    {
        public string Name { get; } = name;

        public void Dispose() => tracker.End(this);
    }
}