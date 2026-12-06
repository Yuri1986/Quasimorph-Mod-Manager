using Microsoft.Extensions.Logging;

namespace QMM.Tests.Unit.Installer.WhenSyncingTheInstallerEntryVersion;

public class ForUnwritableEntry : InstallerEntryTestBase
{
    [Test]
    public async Task AFailedWrite_IsLoggedAsAWarning_AndDoesNotThrow()
    {
        var failure = new UnauthorizedAccessException("denied");
        Registry.With(Key, "InstallLocation", InstallFolder).With(Key, "DisplayVersion", "1.0.0").FailWritesWith(failure);

        CreateSync().Sync();

        await Assert.That(Logger.Collector.LatestRecord.Level).IsEqualTo(LogLevel.Warning);
        await Assert.That(Logger.Collector.LatestRecord.Exception).IsSameReferenceAs(failure);
    }
}