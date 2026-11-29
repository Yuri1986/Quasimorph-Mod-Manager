using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Settings.WhenUpdatingSettings;

public class ForExistingFile : SettingsTestBase
{
    [Test]
    public async Task UnknownKeysAreKept()
    {
        WriteSettingsFile("""{ "schemaVersion": 1, "futureSetting": { "nested": [1, 2] }, "logLevel": "Debug" }""");
        using var services = BuildServices();

        await services.GetRequiredService<ISettingsStore>().UpdateAsync(file => file with { LogRetentionDays = 30 });

        var saved = ReadSettingsFile();
        await Assert.That(saved).Contains("\"futureSetting\"");
        await Assert.That(saved).Contains("\"nested\"");
        await Assert.That(saved).Contains("\"logLevel\": \"Debug\"");
        await Assert.That(saved).Contains("\"logRetentionDays\": 30");
    }

    [Test]
    public async Task OptionsMonitorSeesTheChange()
    {
        using var services = BuildServices();
        var monitor = services.GetRequiredService<IOptionsMonitor<QmmSettings>>();
        await Assert.That(monitor.CurrentValue.LogRetentionDays).IsEqualTo(14);
        var changes = 0;
        using var subscription = monitor.OnChange(_ => changes++);

        await services.GetRequiredService<ISettingsStore>().UpdateAsync(file => file with { LogRetentionDays = 30 });

        await Assert.That(monitor.CurrentValue.LogRetentionDays).IsEqualTo(30);
        await Assert.That(changes).IsGreaterThan(0);
    }

    [Test]
    public async Task OverridesAreNotWritten()
    {
        Environment.WithVariable("QMM_LogLevel", "Error");
        using var services = BuildServices("--LogRetentionDays=90");

        await services.GetRequiredService<ISettingsStore>().UpdateAsync(file => file with { GameFolder = Root });

        var saved = await services.GetRequiredService<ISettingsStore>().LoadAsync();
        await Assert.That(saved.GameFolder).IsEqualTo(Root);
        await Assert.That(saved.LogLevel).IsNull();
        await Assert.That(saved.LogRetentionDays).IsNull();
    }

    [Test]
    public async Task DefaultsAreNotWritten()
    {
        using var services = BuildServices();

        await services.GetRequiredService<ISettingsStore>().UpdateAsync(file => file with { GameFolder = Root });

        var saved = ReadSettingsFile();
        await Assert.That(saved).StartsWith("{\n  \"schemaVersion\": 1,".Replace("\n", System.Environment.NewLine, StringComparison.Ordinal));
        await Assert.That(saved).DoesNotContain("logFolder");
    }

    [Test]
    public async Task NewerFile_IsRefusedAndLeftAlone()
    {
        const string content = """{ "schemaVersion": 99 }""";
        WriteSettingsFile(content);
        using var services = BuildServices();

        await Assert.That(() => services.GetRequiredService<ISettingsStore>()
                .UpdateAsync(file => file with { GameFolder = Root }))
            .Throws<QMM.Core.Storage.Exceptions.JsonFileVersionTooNewException>();
        await Assert.That(ReadSettingsFile()).IsEqualTo(content);
    }

    [Test]
    public async Task CorruptFile_IsReplacedByTheChange()
    {
        WriteSettingsFile("not json");
        using var services = BuildServices();

        await services.GetRequiredService<ISettingsStore>().UpdateAsync(file => file with { GameFolder = Root });

        var saved = await services.GetRequiredService<ISettingsStore>().LoadAsync();
        await Assert.That(saved.GameFolder).IsEqualTo(Root);
        await Assert.That(FileSystem.Directory.GetFiles(AppData, "settings.json.corrupt-*")).HasSingleItem();
    }
}