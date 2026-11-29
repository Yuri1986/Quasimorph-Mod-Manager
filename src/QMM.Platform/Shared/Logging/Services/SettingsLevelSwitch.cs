using Microsoft.Extensions.Options;

using QMM.Core.Settings.Models;

using Serilog.Core;
using Serilog.Events;

namespace QMM.Platform.Shared.Logging.Services;

/// <summary>
/// Serilog level switch that follows the Log level setting, so a new level applies at once. Register it as a
/// singleton: it holds the settings subscription, released on dispose.
/// </summary>
public sealed class SettingsLevelSwitch : LoggingLevelSwitch, IDisposable
{
    private readonly IDisposable? _subscription;

    public SettingsLevelSwitch(IOptionsMonitor<QmmSettings> settings)
        : base(ToEventLevel((settings ?? throw new ArgumentNullException(nameof(settings))).CurrentValue.LogLevel))
    {
        _subscription = settings.OnChange(changed => MinimumLevel = ToEventLevel(changed.LogLevel));
    }

    public void Dispose() => _subscription?.Dispose();

    private static LogEventLevel ToEventLevel(LogLevelSetting level) => level switch
    {
        LogLevelSetting.Debug => LogEventLevel.Debug,
        LogLevelSetting.Warning => LogEventLevel.Warning,
        LogLevelSetting.Error => LogEventLevel.Error,
        _ => LogEventLevel.Information,
    };
}