using Microsoft.Extensions.Logging.Testing;

using NSubstitute;

using QMM.App.Theme.Abstractions;
using QMM.App.Theme.Services;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.Theme.WhenApplyingAppearanceSettings;

public class ShouldFollowTheSettings
{
    private readonly FakeSettingsMonitor _settings = new()
    {
        CurrentValue = new QmmSettings { Theme = ThemeSetting.Dark, Accent = AccentSetting.Blue },
    };

    private readonly AccentPalette _palette = new();
    private readonly IAppearance _appearance = Substitute.For<IAppearance>();

    [Test]
    public async Task Start_AppliesTheCurrentSettings()
    {
        using var sync = CreateSync();

        sync.Start();

        _appearance.Received(1).Apply(ThemeSetting.Dark, _palette.Get(AccentSetting.Blue));
        await Assert.That(_settings.ListenerCount).IsEqualTo(1);
    }

    [Test]
    public async Task ChangedAccent_IsApplied()
    {
        using var sync = CreateSync();
        sync.Start();

        _settings.Change(new QmmSettings { Theme = ThemeSetting.Light, Accent = AccentSetting.Red });

        _appearance.Received(1).Apply(ThemeSetting.Light, _palette.Get(AccentSetting.Red));
        await Assert.That(_appearance.ReceivedCalls().Count()).IsEqualTo(2);
    }

    [Test]
    public async Task OtherSettingChanged_DoesNotRepaint()
    {
        using var sync = CreateSync();
        sync.Start();

        _settings.Change(new QmmSettings { Theme = ThemeSetting.Dark, Accent = AccentSetting.Blue, GameFolder = "game" });

        await Assert.That(_appearance.ReceivedCalls().Count()).IsEqualTo(1);
    }

    [Test]
    public async Task Dispose_StopsListening()
    {
        var sync = CreateSync();
        sync.Start();

        sync.Dispose();

        await Assert.That(_settings.ListenerCount).IsEqualTo(0);
    }

    private AppearanceSync CreateSync() =>
        new(_settings, _palette, _appearance, new ImmediateUiDispatcher(), new FakeLogger<AppearanceSync>());
}