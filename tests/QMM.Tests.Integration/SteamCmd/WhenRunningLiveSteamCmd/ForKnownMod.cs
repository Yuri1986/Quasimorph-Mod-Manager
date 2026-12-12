using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using QMM.Core.DependencyInjection;
using QMM.Core.Settings.Models;
using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Models;
using QMM.Platform.Shared.DependencyInjection;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Integration.SteamCmd.WhenRunningLiveSteamCmd;

/// <summary>
/// Against Valve's real SteamCMD (nightly): bootstraps into a temp folder and downloads a small Quasimorph mod.
/// </summary>
/// <remarks>
/// The settings are built by hand, so every value not set here is the type's default, not QMM's compiled-in default:
/// <see cref="QmmSettings.SteamCmdBusyRetries" /> would be 0, which turns off the retry after Steam answered "Busy"
/// (nightly run 47814659427 failed that way). The test sets the most retries the setting allows, because "Busy" is
/// Steam's temporary state and this test checks QMM's download path, not Steam's load.
/// </remarks>
[Category("Live")]
public sealed class ForKnownMod : IDisposable
{
    private const ulong DoubleBackpackSize = 3348894966;

    private readonly string _root = Path.Combine(Path.GetTempPath(), "qmm-live-steamcmd-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_root))
            {
                Directory.Delete(_root, recursive: true);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // SteamCMD may still hold a file for a moment on Windows; the temp folder is cleaned up later.
        }
    }

    [Test]
    [Timeout(15 * 60 * 1000)]
    public async Task BootstrapsAndDownloadsTheMod(CancellationToken cancellationToken)
    {
        var folder = Path.Combine(_root, "steamcmd");
        using var services = BuildServices(folder);

        var bootstrap = await services.GetRequiredService<ISteamCmdBootstrapper>()
            .BootstrapAsync(folder, null, cancellationToken);
        await Assert.That(bootstrap.Problem).IsNull();

        var download = await services.GetRequiredService<ISteamCmdClient>()
            .DownloadAsync([DoubleBackpackSize], null, cancellationToken);

        await Assert.That(download.Problem).IsNull();
        var item = download.Items.Single();
        await Assert.That(item).IsTypeOf<SteamCmdItemDownloaded>().Because(ReadSteamCmdLogs(folder));
        var path = ((SteamCmdItemDownloaded)item).Path;
        await Assert.That(Directory.Exists(path)).IsTrue();
        await Assert.That(Directory.EnumerateFiles(path, "modmanifest.json", SearchOption.AllDirectories)).IsNotEmpty();
    }

    /// <summary>
    /// SteamCMD's own logs, which say why a download failed in more detail than its console output.
    /// </summary>
    private static string ReadSteamCmdLogs(string folder)
    {
        var logs = Path.Combine(folder, "logs");
        return Directory.Exists(logs)
            ? string.Join(
                Environment.NewLine,
                Directory.EnumerateFiles(logs).Select(file => $"--- {Path.GetFileName(file)}{Environment.NewLine}{File.ReadAllText(file)}"))
            : "SteamCMD wrote no logs.";
    }

    private static ServiceProvider BuildServices(string folder)
    {
        var services = new ServiceCollection();
        services.AddQmmCore();
        services.AddQmmPlatform();
        services.AddQmmSteamCmdPlatform();
        services.AddQmmSteamCmd();
        services.AddSingleton<IOptionsMonitor<QmmSettings>>(new FakeSettingsMonitor
        {
            CurrentValue = new QmmSettings
            {
                SteamCmdFolder = folder,
                SteamCmdBusyRetries = SteamCmdOptions.MaximumBusyRetries,
            },
        });
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        return services.BuildServiceProvider();
    }
}