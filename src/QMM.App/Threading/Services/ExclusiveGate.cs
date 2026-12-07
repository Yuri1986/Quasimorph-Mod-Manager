using QMM.App.Threading.Abstractions;

namespace QMM.App.Threading.Services;

/// <summary>
/// <see cref="IExclusiveGate" /> on a flag. Not thread-safe: it is used on the UI thread. Register it as transient, so
/// every owner (a singleton opener, for example) gets a gate of its own.
/// </summary>
public sealed class ExclusiveGate : IExclusiveGate
{
    private bool _isTaken;

    /// <inheritdoc />
    public IDisposable? TryEnter()
    {
        if (_isTaken)
        {
            return null;
        }

        _isTaken = true;
        return new Entry(this);
    }

    // Frees the gate once, so disposing a handle twice can't free a later run's gate.
    private sealed class Entry : IDisposable
    {
        private ExclusiveGate? _gate;

        public Entry(ExclusiveGate gate)
        {
            _gate = gate;
        }

        public void Dispose()
        {
            if (_gate is { } gate)
            {
                gate._isTaken = false;
                _gate = null;
            }
        }
    }
}