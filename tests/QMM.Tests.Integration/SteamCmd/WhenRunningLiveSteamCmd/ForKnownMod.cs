using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using QMM.Core;
using QMM.Core.Settings.Models;
using QMM.Core.SteamCmd.Abstractions;
using QMM.Platform;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Integration.SteamCmd.WhenRunningLiveSteamCmd;

/// <summary>
/// Against Valve's real SteamCMD (nightly): bootstraps into a temp folder and downloads a small Quasimorph mod.
/// </summary>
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
            .DownloadAsync([DoubleBackpackSize], cancellationToken);

        await Assert.That(download.Problem).IsNull();
        var item = download.Items.Single();
        await Assert.That(item.Error).IsNull();
        await Assert.That(Directory.Exists(item.Path)).IsTrue();
        await Assert.That(Directory.EnumerateFiles(item.Path!, "modmanifest.json", SearchOption.AllDirectories)).IsNotEmpty();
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
            CurrentValue = new QmmSettings { SteamCmdFolder = folder },
        });
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        return services.BuildServiceProvider();
    }
}