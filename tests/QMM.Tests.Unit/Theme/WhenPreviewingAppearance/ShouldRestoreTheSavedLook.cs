using Microsoft.Extensions.Logging.Testing;

using NSubstitute;

using QMM.App.Theme.Abstractions;
using QMM.App.Theme.Services;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.Theme.WhenPreviewingAppearance;

public class ShouldRestoreTheSavedLook
{
    private readonly FakeSettingsMonitor _settings = new()
    {
        CurrentValue = new QmmSettings { Theme = ThemeSetting.Dark, Accent = AccentSetting.Blue },
    };

    private readonly AccentPalette _palette = new();
    private readonly IAppearance _appearance = Substitute.For<IAppearance>();

    [Test]
    public async Task Preview_PaintsTheLookWithoutTheSettings()
    {
        using var sync = CreateSync();
        sync.Start();

        sync.Preview(ThemeSetting.Light, AccentSetting.Green);

        _appearance.Received(1).Apply(ThemeSetting.Light, _palette.Get(AccentSetting.Green));
        await Assert.That(_settings.CurrentValue.Theme).IsEqualTo(ThemeSetting.Dark);
    }

    [Test]
    public async Task EndPreview_PaintsTheSavedLookAgain()
    {
        using var sync = CreateSync();
        sync.Start();
        sync.Preview(ThemeSetting.Light, AccentSetting.Green);

        sync.EndPreview();

        _appearance.Received(2).Apply(ThemeSetting.Dark, _palette.Get(AccentSetting.Blue));
        await Assert.That(_appearance.ReceivedCalls().Count()).IsEqualTo(3);
    }

    [Test]
    public async Task EndPreview_AfterTheLookWasSaved_DoesNotRepaint()
    {
        using var sync = CreateSync();
        sync.Start();
        sync.Preview(ThemeSetting.Light, AccentSetting.Green);
        _settings.Change(new QmmSettings { Theme = ThemeSetting.Light, Accent = AccentSetting.Green });

        sync.EndPreview();

        await Assert.That(_appearance.ReceivedCalls().Count()).IsEqualTo(2);
    }

    private AppearanceSync CreateSync() =>
        new(_settings, _palette, _appearance, new ImmediateUiDispatcher(), new FakeLogger<AppearanceSync>());
}