using Microsoft.Extensions.Options;

using QMM.Core.Settings.Models;

namespace QMM.Tests.Common.Settings.Services;

/// <summary>
/// <see cref="IOptionsMonitor{TOptions}" /> whose <see cref="CurrentValue" /> the test sets directly. Change listeners
/// are called only by <see cref="Change" />.
/// </summary>
public sealed class FakeSettingsMonitor : IOptionsMonitor<QmmSettings>
{
    private readonly List<Action<QmmSettings, string?>> _listeners = [];

    /// <inheritdoc />
    public QmmSettings CurrentValue { get; set; } = new();

    /// <summary>
    /// The number of listeners that haven't been disposed.
    /// </summary>
    public int ListenerCount => _listeners.Count;

    /// <inheritdoc />
    public QmmSettings Get(string? name) => CurrentValue;

    /// <inheritdoc />
    public IDisposable? OnChange(Action<QmmSettings, string?> listener)
    {
        _listeners.Add(listener);
        return new Subscription(() => _listeners.Remove(listener));
    }

    /// <summary>
    /// Sets <see cref="CurrentValue" /> and tells every listener, like a changed <c>settings.json</c> does.
    /// </summary>
    public void Change(QmmSettings settings)
    {
        CurrentValue = settings;
        foreach (var listener in _listeners.ToList())
        {
            listener(settings, null);
        }
    }

    private sealed class Subscription : IDisposable
    {
        private readonly Action _dispose;

        public Subscription(Action dispose)
        {
            _dispose = dispose;
        }

        public void Dispose() => _dispose();
    }
}