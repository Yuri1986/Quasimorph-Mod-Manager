using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Settings.WhenLayeringSettings;

public class ForUnusableFile : SettingsTestBase
{
    [Test]
    public async Task MissingFile_IsReportedAsMissing()
    {
        using var services = BuildServices();

        _ = services.GetRequiredService<IOptionsMonitor<QmmSettings>>().CurrentValue;

        var result = services.GetRequiredService<ISettingsFileReader>().LastResult;
        await Assert.That(result!.Status).IsEqualTo(SettingsFileStatus.Missing);
    }

    [Test]
    [Arguments("not json")]
    [Arguments("""{ "schemaVersion": 1, "logRetentionDays": "abc" }""")]
    [Arguments("""{ "schemaVersion": 1, "logLevel": "Trace" }""")]
    public async Task CorruptFile_FallsBackToDefaultsAndIsMovedAside(string content)
    {
        WriteSettingsFile(content);
        using var services = BuildServices();

        var settings = services.GetRequiredService<IOptionsMonitor<QmmSettings>>().CurrentValue;

        var result = services.GetRequiredService<ISettingsFileReader>().LastResult!;
        await Assert.That(settings.LogRetentionDays).IsEqualTo(14);
        await Assert.That(result.Status).IsEqualTo(SettingsFileStatus.Corrupt);
        await Assert.That(result.Problem).Contains(".corrupt-");
        await Assert.That(FileSystem.File.Exists(SettingsFile)).IsFalse();
    }

    [Test]
    public async Task NewerFile_FallsBackToDefaultsAndIsLeftAlone()
    {
        const string content = """{ "schemaVersion": 99, "logRetentionDays": 30 }""";
        WriteSettingsFile(content);
        using var services = BuildServices();

        var settings = services.GetRequiredService<IOptionsMonitor<QmmSettings>>().CurrentValue;

        var result = services.GetRequiredService<ISettingsFileReader>().LastResult!;
        await Assert.That(settings.LogRetentionDays).IsEqualTo(14);
        await Assert.That(result.Status).IsEqualTo(SettingsFileStatus.TooNew);
        await Assert.That(result.Problem).Contains("Update QMM");
        await Assert.That(ReadSettingsFile()).IsEqualTo(content);
    }

    [Test]
    public async Task UnknownKeys_AreNotSettings()
    {
        WriteSettingsFile("""{ "schemaVersion": 1, "gitHubToken": "secret", "futureSetting": 1 }""");
        using var services = BuildServices();

        var configuration = services.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>();

        await Assert.That(configuration["gitHubToken"]).IsNull();
        await Assert.That(configuration["futureSetting"]).IsNull();
    }
}