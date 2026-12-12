using System.Net;
using System.Runtime.Versioning;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using QMM.Core.DependencyInjection;
using QMM.Core.Settings.Models;
using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Models;
using QMM.Platform.Shared.DependencyInjection;
using QMM.Tests.Common.Http.Services;
using QMM.Tests.Common.Import.Services;
using QMM.Tests.Common.Settings.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.Integration.SteamCmd.WhenBootstrappingAndDownloading;

/// <summary>
/// The real services on a temp folder: the archive (served by a stub) holds a shell script standing in for SteamCMD,
/// so extraction, the execute bit and the process run are all real. Windows runs <c>steamcmd.exe</c>, which a script
/// can't stand in for, so these run on Linux.
/// </summary>
[ExcludeOn(OS.Windows)]
[UnsupportedOSPlatform("windows")]
public sealed class ForFakeSteamCmdScript : IDisposable
{
    private const string FakeSteamCmd = """
        #!/bin/sh
        # Stands in for SteamCMD: prints a result line for each +workshop_download_item <app> <id>.
        while [ $# -gt 0 ]; do
          if [ "$1" = "+workshop_download_item" ]; then
            dir="$(pwd)/steamapps/workshop/content/$2/$3"
            mkdir -p "$dir"
            echo "Downloading item $3 ...Success. Downloaded item $3 to \"$dir\" (1 bytes)"
            shift 3
          else
            shift
          fi
        done
        exit 0
        """;

    private readonly string _root = Path.Combine(Path.GetTempPath(), "qmm-steamcmd-" + Guid.NewGuid().ToString("N"));
    private readonly ServiceProvider _services;

    public ForFakeSteamCmdScript()
    {
        var archive = new TestArchive()
            .ExecutableFile("steamcmd.sh", FakeSteamCmd.ReplaceLineEndings("\n"))
            .Folder("linux32/")
            .ExecutableFile("linux32/steamcmd", "not run")
            .Link("linux32/current", "steamcmd")
            .ToTarGz();
        var http = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(archive),
        });

        var services = new ServiceCollection();
        services.AddQmmCore();
        services.AddQmmPlatform();
        services.AddQmmSteamCmdPlatform();
        services.AddQmmSteamCmd();
        services.AddSingleton<IHttpClientFactory>(new StubHttpClientFactory(http));
        services.AddSingleton<IOptionsMonitor<QmmSettings>>(new FakeSettingsMonitor
        {
            CurrentValue = new QmmSettings { SteamCmdFolder = SteamCmdFolder },
        });
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        _services = services.BuildServiceProvider();
    }

    private string SteamCmdFolder => Path.Combine(_root, "steamcmd");

    public void Dispose()
    {
        _services.Dispose();
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Test]
    public async Task BootstrapMakesTheScriptsExecutableAndRunsThem()
    {
        var result = await _services.GetRequiredService<ISteamCmdBootstrapper>()
            .BootstrapAsync(SteamCmdFolder, null, CancellationToken.None);

        await Assert.That(result.Problem).IsNull();
        var mode = File.GetUnixFileMode(Path.Combine(SteamCmdFolder, "steamcmd.sh"));
        await Assert.That(mode.HasFlag(UnixFileMode.UserExecute)).IsTrue();
        await Assert.That(File.GetUnixFileMode(Path.Combine(SteamCmdFolder, "linux32", "steamcmd")).HasFlag(UnixFileMode.UserExecute))
            .IsTrue();
        await Assert.That(new FileInfo(Path.Combine(SteamCmdFolder, "linux32", "current")).LinkTarget).IsEqualTo("steamcmd");
    }

    [Test]
    public async Task DownloadUsesThePathsTheScriptReports()
    {
        await _services.GetRequiredService<ISteamCmdBootstrapper>()
            .BootstrapAsync(SteamCmdFolder, null, CancellationToken.None);

        var result = await _services.GetRequiredService<ISteamCmdClient>()
            .DownloadAsync([3348894966UL, 42UL], null, CancellationToken.None);

        await Assert.That(result.Problem).IsNull();
        await Assert.That(result.Items.All(item => item.IsSuccess)).IsTrue();
        var downloaded = (SteamCmdItemDownloaded)result.Items[1];
        await Assert.That(downloaded.Path).EndsWith("/steamapps/workshop/content/2059170/42");
        await Assert.That(Directory.Exists(downloaded.Path)).IsTrue();
        await Assert.That(Directory.Exists(Path.Combine(SteamCmdFolder, "steamapps", "workshop", "content", "2059170", "42")))
            .IsTrue();
    }
}