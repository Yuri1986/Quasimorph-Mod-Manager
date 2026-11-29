using Microsoft.Extensions.Options;

using QMM.Core.Settings.Models;

namespace QMM.Tests.Common.Settings.Services;

/// <summary>
/// <see cref="IOptionsMonitor{TOptions}" /> whose <see cref="CurrentValue" /> the test sets directly. Change
/// listeners are never called.
/// </summary>
public sealed class FakeSettingsMonitor : IOptionsMonitor<QmmSettings>
{
    /// <inheritdoc />
    public QmmSettings CurrentValue { get; set; } = new();

    /// <inheritdoc />
    public QmmSettings Get(string? name) => CurrentValue;

    /// <inheritdoc />
    public IDisposable? OnChange(Action<QmmSettings, string?> listener) => null;
}