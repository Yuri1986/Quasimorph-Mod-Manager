using NSubstitute;

using QMM.Core.Logging.Models;

namespace QMM.Tests.Unit.Logging.WhenSelectingLogFolder;

public class ForUnwritableFolder : LogTargetTestBase
{
    [Test]
    public async Task ReadOnlySetting_FallsBackToAppData()
    {
        var folder = PathUnderRoot("read-only");
        Probe.CanWrite(folder).Returns(false);

        var target = Select(folder);

        await Assert.That(target.Folder).IsEqualTo(AppDataLogs);
        await Assert.That(target.Status).IsEqualTo(LogTargetStatus.Fallback);
        await Assert.That(target.Problem).IsEqualTo($"Log folder {folder} can't be written; logging to {AppDataLogs}");
    }

    [Test]
    public async Task RelativeSetting_FallsBackToAppData()
    {
        var target = Select("logs");

        await Assert.That(target.Folder).IsEqualTo(AppDataLogs);
        await Assert.That(target.Status).IsEqualTo(LogTargetStatus.Fallback);
    }

    [Test]
    public async Task NoWritableFolder_MeansNoLogFile()
    {
        Probe.CanWrite(Arg.Any<string>()).Returns(false);
        var folder = PathUnderRoot("read-only");

        var target = Select(folder);

        await Assert.That(target)
            .IsEqualTo(new LogTarget(null, LogTargetStatus.None, $"Log folder {folder} can't be written; no log file"));
    }
}