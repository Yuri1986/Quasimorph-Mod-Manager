using System.IO.Abstractions;

using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.Logging.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Integration.Logging.WhenCleaningOldLogFilesOnDisk;

public class ForMixedFolder : OnDiskLoggingTestBase
{
    private string AddFile(string name, int daysOld)
    {
        Directory.CreateDirectory(LogFolder);
        var path = Path.Combine(LogFolder, name);
        File.WriteAllText(path, "entry");
        File.SetLastWriteTimeUtc(path, Start.UtcDateTime.AddDays(-daysOld));
        return path;
    }

    [Test]
    public async Task OnlyOldLogFilesOfOtherRunsAreDeleted()
    {
        var old = AddFile("qmm-20250101T000000Z.log", 30);
        var oldContinuation = AddFile("qmm-20250101T000000Z_001.log", 30);
        var recent = AddFile("qmm-20261120T000000Z.log", 9);
        var other = AddFile("notes.log", 30);
        var current = AddFile("qmm-20261129T163005Z.log", 30);
        var cleaner = new LogRetentionCleaner(
            new FileSystem(),
            new FakeClock(Start),
            new LogFileNaming(),
            NullLogger<LogRetentionCleaner>.Instance);

        var deleted = cleaner.Clean(LogFolder, Start, 14);

        await Assert.That(deleted).IsEqualTo(2);
        await Assert.That(File.Exists(old)).IsFalse();
        await Assert.That(File.Exists(oldContinuation)).IsFalse();
        await Assert.That(File.Exists(recent)).IsTrue();
        await Assert.That(File.Exists(other)).IsTrue();
        await Assert.That(File.Exists(current)).IsTrue();
    }
}