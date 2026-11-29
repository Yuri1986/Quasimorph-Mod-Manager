using NSubstitute;

using QMM.Core.Settings.Models;
using QMM.Platform.Shared.Logging.Services;

using Serilog.Events;

namespace QMM.Tests.Unit.Logging.WhenChangingLogLevel;

public class ShouldApplyAtOnce : LoggingTestBase
{
    private Action<QmmSettings, string?>? _listener;
    private readonly IDisposable _subscription = Substitute.For<IDisposable>();

    public ShouldApplyAtOnce()
    {
        SettingsMonitor.OnChange(Arg.Do<Action<QmmSettings, string?>>(listener => _listener = listener))
            .Returns(_subscription);
    }

    [Test]
    public async Task StartingFromTheSetting()
    {
        Settings.LogLevel = LogLevelSetting.Warning;

        using var levelSwitch = new SettingsLevelSwitch(SettingsMonitor);

        await Assert.That(levelSwitch.MinimumLevel).IsEqualTo(LogEventLevel.Warning);
    }

    [Test]
    [Arguments(LogLevelSetting.Debug, LogEventLevel.Debug)]
    [Arguments(LogLevelSetting.Information, LogEventLevel.Information)]
    [Arguments(LogLevelSetting.Warning, LogEventLevel.Warning)]
    [Arguments(LogLevelSetting.Error, LogEventLevel.Error)]
    public async Task WhenTheSettingChanges(LogLevelSetting setting, LogEventLevel expected)
    {
        using var levelSwitch = new SettingsLevelSwitch(SettingsMonitor);

        _listener!(new QmmSettings { LogLevel = setting }, null);

        await Assert.That(levelSwitch.MinimumLevel).IsEqualTo(expected);
    }

    [Test]
    public async Task UntilDisposed()
    {
        var levelSwitch = new SettingsLevelSwitch(SettingsMonitor);

        levelSwitch.Dispose();

        _subscription.Received(1).Dispose();
        await Assert.That(_listener).IsNotNull();
    }
}