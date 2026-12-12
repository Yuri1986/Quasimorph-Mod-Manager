using NSubstitute;

using QMM.Core.Logging.Models;
using QMM.Core.Logging.Services;
using QMM.Core.Storage.Services;

namespace QMM.Tests.Unit.Logging.WhenStartingLogSession;

public class ShouldFixTheFileAtStart : LoggingTestBase
{
    private LogSession Start() =>
        new(Clock, SettingsMonitor, new LogTargetSelector(FileSystem, Paths, Probe, new PathContainment(FileSystem, Location)), new LogFileNaming(), FileSystem);

    [Test]
    public async Task NamedByTheStartTime()
    {
        var folder = PathUnderRoot("logs");
        Settings.LogFolder = folder;

        var session = Start();

        await Assert.That(session.StartedAt).IsEqualTo(Clock.UtcNow);
        await Assert.That(session.FilePath).IsEqualTo(FileSystem.Path.Combine(folder, "qmm-20260102T030405Z.log"));
        await Assert.That(session.FileSizeLimitBytes).IsEqualTo(1024 * 1024);
    }

    [Test]
    public async Task UnchangedByLaterSettings()
    {
        var folder = PathUnderRoot("logs");
        Settings.LogFolder = folder;
        var session = Start();

        Settings = new() { LogFolder = PathUnderRoot("other"), LogFileSizeLimitBytes = 5 };

        await Assert.That(session.Target.Folder).IsEqualTo(folder);
        await Assert.That(session.FileSizeLimitBytes).IsEqualTo(1024 * 1024);
    }

    [Test]
    public async Task WithoutAFileWhenNoFolderCanBeWritten()
    {
        Probe.CanWrite(Arg.Any<string>()).Returns(false);

        var session = Start();

        await Assert.That(session.Target.Status).IsEqualTo(LogTargetStatus.None);
        await Assert.That(session.FilePath).IsNull();
    }
}