using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using QMM.App.Startup.Models;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Composition.WhenBuildingContainer;

public class ShouldResolveSettings : ContainerTestBase
{
    // Never the real <AppData>: resolving the settings reads settings.json, and moves it aside when corrupt.
    private static readonly string AppData = Path.Combine(Path.GetTempPath(), "qmm-unit", "settings-app-data");

    [Test]
    public async Task WithAValidatorForEverySetting()
    {
        using var services = Build(new StartupOptions(false, AppData, false));

        var results = services.GetRequiredService<ISettingsValidationService>().Validate();

        await Assert.That(results.Count).IsEqualTo(Enum.GetValues<SettingKey>().Length);
        await Assert.That(services.GetRequiredService<IOptionsMonitor<QmmSettings>>().CurrentValue.LogFolder)
            .IsEqualTo(Path.Combine(AppData, "logs"));
    }

    [Test]
    public async Task SharingTheStatefulOnes()
    {
        using var services = Build(new StartupOptions(false, AppData, false));

        await Assert.That(services.GetRequiredService<ISettingsStore>())
            .IsSameReferenceAs(services.GetRequiredService<ISettingsStore>());
        await Assert.That(services.GetRequiredService<ISettingsFileReader>())
            .IsSameReferenceAs(services.GetRequiredService<ISettingsFileReader>());
        await Assert.That(services.GetRequiredService<ISavedSettingsHandoff>())
            .IsSameReferenceAs(services.GetRequiredService<ISavedSettingsHandoff>());
        await Assert.That(services.GetRequiredService<IConfigurationRoot>())
            .IsSameReferenceAs(services.GetRequiredService<IConfiguration>());
    }

    [Test]
    public async Task WithCommandLineOverrides()
    {
        using var services = Build(new StartupOptions(false, AppData, false) { SettingArguments = ["--LogLevel=Error"] });

        var settings = services.GetRequiredService<IOptionsMonitor<QmmSettings>>().CurrentValue;

        await Assert.That(settings.LogLevel).IsEqualTo(LogLevelSetting.Error);
    }
}