using System.IO.Abstractions;
using System.Runtime.Versioning;

using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.DesktopIntegration.Abstractions;
using QMM.Core.DesktopIntegration.Models;
using QMM.Core.DesktopIntegration.Services;
using QMM.Core.Host.Abstractions;
using QMM.Core.Processes.Abstractions;
using QMM.Platform.Linux.DesktopIntegration.Services;
using QMM.Platform.Linux.Host.Services;
using QMM.Tests.Common.Host.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.Unit.DesktopIntegration.WhenRefreshingLinuxEntries;

[ExcludeOn(OS.Windows)]
[UnsupportedOSPlatform("windows")]
public class ShouldReadEachEntryOnce
{
    private const string Executable = "/opt/qmm/QMM";
    private const string Home = "/home/player";

    private readonly IFileSystem _fileSystem = Substitute.For<IFileSystem>();
    private readonly IXdgDirectories _xdg = Substitute.For<IXdgDirectories>();
    private readonly DesktopEntryFormatter _formatter = new();

    public ShouldReadEachEntryOnce()
    {
        _xdg.Home.Returns(Home);
        _xdg.DataHome.Returns(Home + "/.local/share");
        _xdg.ConfigHome.Returns(Home + "/.config");
        _fileSystem.File.Exists(Arg.Any<string>()).Returns(false);
    }

    private static string MenuEntry => Home + "/.local/share/applications/quasimorph-mod-manager.desktop";

    private static string DesktopShortcut => Home + "/Desktop/quasimorph-mod-manager.desktop";

    [Test]
    public async Task WhenBothEntriesAlreadyPointAtQmm()
    {
        AddEntry(MenuEntry, Executable);
        AddEntry(DesktopShortcut, Executable);

        await Create().RefreshAsync();

        _fileSystem.File.Received(1).ReadAllText(MenuEntry);
        _fileSystem.File.Received(1).ReadAllText(DesktopShortcut);
        _fileSystem.File.DidNotReceive().WriteAllText(Arg.Any<string>(), Arg.Any<string>());
        await Assert.That(_fileSystem.File.ReceivedCalls().Count(call => call.GetMethodInfo().Name == "ReadAllText"))
            .IsEqualTo(2);
    }

    [Test]
    public async Task WhenOnlyTheMenuEntryExists()
    {
        AddEntry(MenuEntry, Executable);

        await Create().RefreshAsync();

        _fileSystem.File.Received(1).ReadAllText(MenuEntry);
        _fileSystem.File.DidNotReceive().ReadAllText(DesktopShortcut);
        await Assert.That(await Create().GetStateAsync()).IsEqualTo(new DesktopIntegrationState(true, false));
    }

    private void AddEntry(string path, string target)
    {
        _fileSystem.File.Exists(path).Returns(true);
        _fileSystem.File.ReadAllText(path).Returns(_formatter.Format(target, iconName: DesktopEntryNames.Id));
    }

    private LinuxDesktopIntegration Create() =>
        new(
            _fileSystem,
            new RunningAppImage(new FakeSystemEnvironment()),
            _xdg,
            Substitute.For<IProcessRunner>(),
            Substitute.For<IApplicationIcon>(),
            new ApplicationExecutable(Executable),
            _formatter,
            NullLogger<LinuxDesktopIntegration>.Instance);
}