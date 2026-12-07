using Microsoft.Extensions.Logging;

namespace QMM.Tests.Unit.Installer.WhenSyncingTheInstallerEntryVersion;

public class ForUnreadableEntry : InstallerEntryTestBase
{
    [Test]
    public async Task AFailedRead_IsLoggedAsAWarning_AndDoesNotThrow()
    {
        var failure = new UnauthorizedAccessException("denied");
        Registry.With(Key, "InstallLocation", InstallFolder).FailReadsWith(failure);

        CreateSync().Sync();

        await Assert.That(Logger.Collector.LatestRecord.Level).IsEqualTo(LogLevel.Warning);
        await Assert.That(Logger.Collector.LatestRecord.Exception).IsSameReferenceAs(failure);
        await Assert.That(Registry.Writes).IsEqualTo(0);
    }
}