using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Models;

namespace QMM.Core.Queue.Services;

/// <summary>
/// <see cref="IQueueActivity" /> in a dictionary under a lock. <see cref="Changed" /> is raised outside the lock, and
/// only when something changed.
/// </summary>
public sealed class QueueActivity : IQueueActivity
{
    private readonly Lock _lock = new();
    private readonly Dictionary<string, QueueEntryActivity> _activities = new(StringComparer.Ordinal);

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public QueueEntryActivity? Of(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        lock (_lock)
        {
            return _activities.TryGetValue(key, out var activity) ? activity : null;
        }
    }

    /// <inheritdoc />
    public void Set(IEnumerable<string> keys, QueueEntryActivity activity)
    {
        ArgumentNullException.ThrowIfNull(keys);
        var changed = false;
        lock (_lock)
        {
            foreach (var key in keys)
            {
                if (!_activities.TryGetValue(key, out var current) || current != activity)
                {
                    _activities[key] = activity;
                    changed = true;
                }
            }
        }

        RaiseIf(changed);
    }

    /// <inheritdoc />
    public void Clear(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        bool changed;
        lock (_lock)
        {
            changed = _activities.Remove(key);
        }

        RaiseIf(changed);
    }

    /// <inheritdoc />
    public void ClearAll()
    {
        bool changed;
        lock (_lock)
        {
            changed = _activities.Count > 0;
            _activities.Clear();
        }

        RaiseIf(changed);
    }

    private void RaiseIf(bool changed)
    {
        if (changed)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}