using System.IO.Abstractions;
using System.Runtime.Versioning;

using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.DesktopIntegration.Abstractions;
using QMM.Core.DesktopIntegration.Models;
using QMM.Core.DesktopIntegration.Services;
using QMM.Core.Host.Abstractions;
using QMM.Core.Host.Exceptions;
using QMM.Core.Processes.Abstractions;
using QMM.Platform.Linux.DesktopIntegration.Services;
using QMM.Platform.Linux.Host.Services;
using QMM.Tests.Common.Host.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.Unit.DesktopIntegration.WhenReadingLinuxEntries;

// GetState runs in the constructors of the Settings window's and the wizard's view models, so it must never throw.
[ExcludeOn(OS.Windows)]
[UnsupportedOSPlatform("windows")]
public class ForUnreadableFolders
{
    private const string Home = "/home/player";

    private readonly IFileSystem _fileSystem = Substitute.For<IFileSystem>();
    private readonly IXdgDirectories _xdg = Substitute.For<IXdgDirectories>();

    public ForUnreadableFolders()
    {
        _xdg.Home.Returns(Home);
        _xdg.DataHome.Returns(Home + "/.local/share");
        _xdg.ConfigHome.Returns(Home + "/.config");
        _fileSystem.File.Exists(Arg.Any<string>()).Returns(false);
    }

    [Test]
    public async Task AnUnreadableUserDirsFile_CountsAsNoEntries()
    {
        _fileSystem.File.Exists(Home + "/.config/user-dirs.dirs").Returns(true);
        _fileSystem.File.ReadAllLines(Home + "/.config/user-dirs.dirs").Returns(_ => throw new UnauthorizedAccessException("denied"));

        await Assert.That(Create().GetState()).IsEqualTo(DesktopIntegrationState.None);
    }

    [Test]
    public async Task AMissingHomeFolder_CountsAsNoEntries()
    {
        _xdg.Home.Returns(_ => throw new HomeFolderNotFoundException());
        _xdg.DataHome.Returns(_ => throw new HomeFolderNotFoundException());
        _xdg.ConfigHome.Returns(_ => throw new HomeFolderNotFoundException());

        await Assert.That(Create().GetState()).IsEqualTo(DesktopIntegrationState.None);
    }

    private LinuxDesktopIntegration Create() =>
        new(
            _fileSystem,
            new RunningAppImage(new FakeSystemEnvironment()),
            _xdg,
            Substitute.For<IProcessRunner>(),
            Substitute.For<IApplicationIcon>(),
            new ApplicationExecutable("/opt/qmm/QMM"),
            new DesktopEntryFormatter(),
            NullLogger<LinuxDesktopIntegration>.Instance);
}