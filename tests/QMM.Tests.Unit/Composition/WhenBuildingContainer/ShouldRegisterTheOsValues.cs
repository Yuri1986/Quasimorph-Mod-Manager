using Microsoft.Extensions.DependencyInjection;

using QMM.Core.GameLaunch.Models;
using QMM.Core.Shell.Models;
using QMM.Core.SteamCmd.Models;
using QMM.Core.WorkshopBrowser.Models;

using TUnit.Core.Enums;

namespace QMM.Tests.Unit.Composition.WhenBuildingContainer;

// Each OS registers its own constant values; the other OS's values are checked on that OS's CI runner.
public class ShouldRegisterTheOsValues : ContainerTestBase
{
    [Test]
    [RunOn(OS.Windows)]
    public async Task OnWindows()
    {
        using var services = Build();

        await Assert.That(services.GetRequiredService<ShellOpener>()).IsEqualTo(new ShellOpener("explorer", ExitCodeIsReliable: false));
        await Assert.That(services.GetRequiredService<UrlOpener>())
            .IsEqualTo(new UrlOpener("rundll32", "url.dll,FileProtocolHandler", ExitCodeIsReliable: false));
        await Assert.That(services.GetRequiredService<GameExecutable>()).IsEqualTo(new GameExecutable("Quasimorph.exe"));
        var steamCmd = services.GetRequiredService<SteamCmdPlatform>();
        await Assert.That(steamCmd.ExecutableName).IsEqualTo("steamcmd.exe");
        await Assert.That(steamCmd.ArchiveUri.AbsolutePath).EndsWith("/steamcmd.zip");
        await Assert.That(steamCmd.MissingLibraryHint).IsNull();
        await Assert.That(services.GetRequiredService<WebViewEnginePlatform>().MissingEngineHint).Contains("WebView2");
    }

    [Test]
    [RunOn(OS.Linux)]
    public async Task OnLinux()
    {
        using var services = Build();

        await Assert.That(services.GetRequiredService<ShellOpener>()).IsEqualTo(new ShellOpener("xdg-open", ExitCodeIsReliable: true));
        await Assert.That(services.GetRequiredService<UrlOpener>())
            .IsEqualTo(new UrlOpener("xdg-open", LeadingArgument: null, ExitCodeIsReliable: true));
        await Assert.That(services.GetRequiredService<GameExecutable>()).IsEqualTo(new GameExecutable("Quasimorph.x86_64"));
        var steamCmd = services.GetRequiredService<SteamCmdPlatform>();
        await Assert.That(steamCmd.ExecutableName).IsEqualTo("steamcmd.sh");
        await Assert.That(steamCmd.ArchiveUri.AbsolutePath).EndsWith("/steamcmd_linux.tar.gz");
        await Assert.That(steamCmd.MissingLibraryHint).Contains("lib32gcc-s1");
        await Assert.That(services.GetRequiredService<WebViewEnginePlatform>().MissingEngineHint).Contains("WebKitGTK");
    }

    [Test]
    public async Task AsSingleInstances()
    {
        using var services = Build();

        await Assert.That(services.GetRequiredService<ShellOpener>()).IsSameReferenceAs(services.GetRequiredService<ShellOpener>());
        await Assert.That(services.GetRequiredService<UrlOpener>()).IsSameReferenceAs(services.GetRequiredService<UrlOpener>());
        await Assert.That(services.GetRequiredService<SteamCmdPlatform>())
            .IsSameReferenceAs(services.GetRequiredService<SteamCmdPlatform>());
    }
}