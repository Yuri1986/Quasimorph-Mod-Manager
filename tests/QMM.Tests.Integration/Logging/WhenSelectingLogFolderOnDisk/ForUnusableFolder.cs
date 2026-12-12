using System.IO.Abstractions;

using NSubstitute;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Logging.Models;
using QMM.Core.Logging.Services;
using QMM.Core.Settings.Services;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.AppData.Services;

namespace QMM.Tests.Integration.Logging.WhenSelectingLogFolderOnDisk;

// A folder path taken by a file can't be created on any OS, even when tests run as root (where read-only
// permissions don't stop writes).
public class ForUnusableFolder : OnDiskLoggingTestBase
{
    private static LogTarget Select(string configured, string appDataLogs)
    {
        var paths = Substitute.For<IAppDataPaths>();
        paths.LogsFolder.Returns(appDataLogs);
        var fileSystem = new FileSystem();
        return new LogTargetSelector(fileSystem, paths, new WriteAccessProbe(fileSystem), new PathContainment(fileSystem, new FixedAppDataLocation(Path.GetTempPath()))).Select(configured);
    }

    private string Blocked(string name)
    {
        var path = Path.Combine(TempRoot, name);
        File.WriteAllText(path, "not a folder");
        return Path.Combine(path, "logs");
    }

    [Test]
    public async Task ItFallsBackToAppDataLogs()
    {
        var appDataLogs = Path.Combine(TempRoot, "app-data", "logs");

        var target = Select(Blocked("configured"), appDataLogs);

        await Assert.That(target.Status).IsEqualTo(LogTargetStatus.Fallback);
        await Assert.That(target.Folder).IsEqualTo(appDataLogs);
        await Assert.That(Directory.Exists(appDataLogs)).IsTrue();
    }

    [Test]
    public async Task WithoutAUsableFallback_ThereIsNoLogFile()
    {
        var target = Select(Blocked("configured"), Blocked("app-data"));

        await Assert.That(target.Status).IsEqualTo(LogTargetStatus.None);
        await Assert.That(target.Folder).IsNull();
    }
}