using Microsoft.Extensions.Logging;

namespace QMM.Tests.Unit.Installer.WhenSyncingTheInstallerEntryVersion;

public class ForInstalledCopy : InstallerEntryTestBase
{
    [Test]
    public async Task AnOlderVersion_IsReplacedByTheRunningOne()
    {
        // Inno Setup records the folder with a trailing separator.
        Registry.With(Key, "InstallLocation", InstallFolder + Path.DirectorySeparatorChar).With(Key, "DisplayVersion", "1.2.2");

        CreateSync().Sync();

        await Assert.That(Registry.GetString(Key, "DisplayVersion")).IsEqualTo(RunningVersion);
        await Assert.That(Logger.Collector.LatestRecord.Level).IsEqualTo(LogLevel.Information);
    }

    [Test]
    public async Task TheSameVersion_IsNotWrittenAgain()
    {
        Registry.With(Key, "InstallLocation", InstallFolder).With(Key, "DisplayVersion", RunningVersion);

        CreateSync().Sync();

        await Assert.That(Registry.Writes).IsEqualTo(0);
    }

    [Test]
    public async Task TheFolderMatchesWhateverItsLetterCase()
    {
        Registry.With(Key, "InstallLocation", InstallFolder.ToUpperInvariant()).With(Key, "DisplayVersion", "1.0.0");

        CreateSync().Sync();

        await Assert.That(Registry.GetString(Key, "DisplayVersion")).IsEqualTo(RunningVersion);
    }
}