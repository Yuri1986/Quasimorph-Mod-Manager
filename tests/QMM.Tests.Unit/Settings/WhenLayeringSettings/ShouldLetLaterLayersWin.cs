using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using QMM.Core.Settings.Models;
using QMM.Core.Settings.Services;

namespace QMM.Tests.Unit.Settings.WhenLayeringSettings;

public class ShouldLetLaterLayersWin : SettingsTestBase
{
    [Test]
    public async Task WithoutFile_DefaultsApply()
    {
        using var services = BuildServices();

        var settings = services.GetRequiredService<IOptionsMonitor<QmmSettings>>().CurrentValue;

        await Assert.That(settings.GameFolder).IsNull();
        await Assert.That(settings.ModsFolder).IsNull();
        await Assert.That(settings.GameDataFolder).IsNull();
        await Assert.That(settings.LaunchCommand).IsNull();
        await Assert.That(settings.SteamCmdFolder).IsEqualTo(FileSystem.Path.Combine(AppData, "steamcmd"));
        await Assert.That(settings.SteamCmdBusyRetries).IsEqualTo(1);
        await Assert.That(settings.GameProcessNames).IsEquivalentTo(["Quasimorph.exe", "Quasimorph"]);
        await Assert.That(settings.ModFolderNaming).IsEqualTo(ModFolderNaming.IdAndTitle);
        await Assert.That(settings.CheckQmmUpdatesOnStartup).IsTrue();
        await Assert.That(settings.CheckModUpdatesOnStartup).IsTrue();
        await Assert.That(settings.QmmUpdateChannel).IsEqualTo(QmmUpdateChannel.Stable);
        await Assert.That(settings.WorkshopStartPage).IsEqualTo(SettingDefaultValues.WorkshopBrowseUrl);
        await Assert.That(settings.LogFolder).IsEqualTo(FileSystem.Path.Combine(AppData, "logs"));
        await Assert.That(settings.LogFileSizeLimitBytes).IsEqualTo(10485760);
        await Assert.That(settings.LogRetentionDays).IsEqualTo(14);
        await Assert.That(settings.LogLevel).IsEqualTo(LogLevelSetting.Information);
        await Assert.That(settings.Theme).IsEqualTo(ThemeSetting.System);
        await Assert.That(settings.Accent).IsEqualTo(AccentSetting.Orange);
    }

    [Test]
    public async Task FileOverridesDefaults()
    {
        WriteSettingsFile("""
            { "schemaVersion": 1, "logRetentionDays": 30, "logLevel": "Debug", "qmmUpdateChannel": "ReleaseCandidate",
              "modFolderNaming": "IdOnly", "gameFolder": "game", "theme": "Light", "accent": "Teal" }
            """);
        using var services = BuildServices();

        var settings = services.GetRequiredService<IOptionsMonitor<QmmSettings>>().CurrentValue;

        await Assert.That(settings.LogRetentionDays).IsEqualTo(30);
        await Assert.That(settings.LogLevel).IsEqualTo(LogLevelSetting.Debug);
        await Assert.That(settings.QmmUpdateChannel).IsEqualTo(QmmUpdateChannel.ReleaseCandidate);
        await Assert.That(settings.ModFolderNaming).IsEqualTo(ModFolderNaming.IdOnly);
        await Assert.That(settings.GameFolder).IsEqualTo("game");
        await Assert.That(settings.Theme).IsEqualTo(ThemeSetting.Light);
        await Assert.That(settings.Accent).IsEqualTo(AccentSetting.Teal);
        await Assert.That(settings.LogFileSizeLimitBytes).IsEqualTo(10485760);
        await Assert.That(settings.SteamCmdBusyRetries).IsEqualTo(1);
    }

    [Test]
    public async Task EnvironmentOverridesFile()
    {
        WriteSettingsFile("""{ "schemaVersion": 1, "logRetentionDays": 30, "logLevel": "Debug" }""");
        Environment.WithVariable("QMM_LogRetentionDays", "60").WithVariable("OTHER_LogLevel", "Error");
        using var services = BuildServices();

        var settings = services.GetRequiredService<IOptionsMonitor<QmmSettings>>().CurrentValue;

        await Assert.That(settings.LogRetentionDays).IsEqualTo(60);
        await Assert.That(settings.LogLevel).IsEqualTo(LogLevelSetting.Debug);
    }

    [Test]
    public async Task CommandLineOverridesEnvironment()
    {
        Environment.WithVariable("QMM_LogRetentionDays", "60").WithVariable("QMM_LogLevel", "Warning");
        using var services = BuildServices("--LogRetentionDays=90", "--version", "--app-data");

        var settings = services.GetRequiredService<IOptionsMonitor<QmmSettings>>().CurrentValue;

        await Assert.That(settings.LogRetentionDays).IsEqualTo(90);
        await Assert.That(settings.LogLevel).IsEqualTo(LogLevelSetting.Warning);
    }

    [Test]
    public async Task EnvironmentSectionSeparatorAddressesListItems()
    {
        Environment.WithVariable("QMM_GameProcessNames__0", "Wine.exe");
        using var services = BuildServices();

        var settings = services.GetRequiredService<IOptionsMonitor<QmmSettings>>().CurrentValue;

        await Assert.That(settings.GameProcessNames[0]).IsEqualTo("Wine.exe");
    }
}