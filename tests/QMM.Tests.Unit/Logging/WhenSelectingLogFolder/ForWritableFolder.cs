using QMM.Core.Logging.Models;

namespace QMM.Tests.Unit.Logging.WhenSelectingLogFolder;

public class ForWritableFolder : LogTargetTestBase
{
    [Test]
    public async Task TheSetting_IsUsedAndCreated()
    {
        var folder = PathUnderRoot("custom", "logs");

        var target = Select(folder);

        await Assert.That(target).IsEqualTo(new LogTarget(folder, LogTargetStatus.Configured, null));
        await Assert.That(FileSystem.Directory.Exists(folder)).IsTrue();
    }

    [Test]
    public async Task AnEmptySetting_MeansTheAppDataFolder()
    {
        var target = Select(null);

        await Assert.That(target).IsEqualTo(new LogTarget(AppDataLogs, LogTargetStatus.Configured, null));
    }
}