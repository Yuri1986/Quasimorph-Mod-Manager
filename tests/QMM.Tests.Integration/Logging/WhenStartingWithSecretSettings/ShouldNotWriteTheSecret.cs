using Microsoft.Extensions.DependencyInjection;

using QMM.Core.DependencyInjection;
using QMM.Core.Logging.Abstractions;
using QMM.Platform.Shared.DependencyInjection;

namespace QMM.Tests.Integration.Logging.WhenStartingWithSecretSettings;

public class ShouldNotWriteTheSecret : OnDiskLoggingTestBase
{
    private const string Secret = "github_pat_never-log-me-0123456789";

    [Test]
    // Log level Error: the first entries are written whatever the level.
    public async Task FromTheFileOrTheCommandLine()
    {
        var appData = Path.Combine(TempRoot, "app-data");
        Directory.CreateDirectory(appData);
        await File.WriteAllTextAsync(
            Path.Combine(appData, "settings.json"),
            $$"""{ "schemaVersion": 1, "gitHubToken": "{{Secret}}", "logLevel": "Error" }""");

        var services = new ServiceCollection();
        services.AddQmmCore();
        services.AddQmmPlatform();
        services.AddQmmAppData(appData);
        services.AddQmmSettings([$"--GitHubToken={Secret}"]);
        services.AddQmmSteamCmdPlatform();
        services.AddQmmLogging();
        services.AddQmmPlatformLogging();
        using (var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true }))
        {
            provider.GetRequiredService<ILoggingStartup>().Run();
        }

        var files = Directory.GetFiles(Path.Combine(appData, "logs"), "qmm-*.log");
        var text = await File.ReadAllTextAsync(files.Single());

        await Assert.That(text).Contains("Setting GitHubToken = not set");
        await Assert.That(text).Contains("Setting LogLevel = Error");
        await Assert.That(text).DoesNotContain(Secret);
    }
}