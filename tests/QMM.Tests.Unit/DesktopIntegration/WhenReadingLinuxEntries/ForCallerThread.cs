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
using QMM.Tests.Common.Threading.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.Unit.DesktopIntegration.WhenReadingLinuxEntries;

/// <summary>
/// Reading, writing and deleting the entries is synchronous file work, which mustn't run on the caller's (UI) thread
/// (review PA-D6).
/// </summary>
[ExcludeOn(OS.Windows)]
[UnsupportedOSPlatform("windows")]
public sealed class ForCallerThread : IDisposable
{
    private const string Home = "/home/player";

    private readonly IFileSystem _fileSystem = Substitute.For<IFileSystem>();
    private readonly IXdgDirectories _xdg = Substitute.For<IXdgDirectories>();
    private readonly BlockingGate _gate = new();

    public ForCallerThread()
    {
        _xdg.Home.Returns(Home);
        _xdg.DataHome.Returns(Home + "/.local/share");
        _xdg.ConfigHome.Returns(Home + "/.config");
        _fileSystem.File.Exists(Arg.Any<string>()).Returns(_ =>
        {
            _gate.Wait();
            return false;
        });
    }

    public void Dispose() => _gate.Dispose();

    [Test]
    public async Task TheStateIsReadOffTheCallersThread()
    {
        var returned = await _gate.ReturnsWhileClosedAsync(() => Create().GetStateAsync());

        await Assert.That(returned).IsTrue();
    }

    [Test]
    public async Task RemovingTheEntriesRunsOffTheCallersThread()
    {
        var returned = await _gate.ReturnsWhileClosedAsync(() => Create().ApplyAsync(DesktopIntegrationState.None));

        await Assert.That(returned).IsTrue();
    }

    [Test]
    public async Task RefreshingRunsOffTheCallersThread()
    {
        var returned = await _gate.ReturnsWhileClosedAsync(() => Create().RefreshAsync());

        await Assert.That(returned).IsTrue();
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