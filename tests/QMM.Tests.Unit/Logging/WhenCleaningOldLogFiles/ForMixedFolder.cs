using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using QMM.Core.Logging.Services;

namespace QMM.Tests.Unit.Logging.WhenCleaningOldLogFiles;

public class ForMixedFolder : LoggingTestBase
{
    private readonly FakeLogger<LogRetentionCleaner> _logger = new();
    private readonly string _folder;
    private readonly DateTimeOffset _runStart;

    public ForMixedFolder()
    {
        _folder = PathUnderRoot("logs");
        FileSystem.Directory.CreateDirectory(_folder);
        _runStart = Clock.UtcNow;
    }

    private int Clean() =>
        new LogRetentionCleaner(FileSystem, Clock, new LogFileNaming(), _logger).Clean(_folder, _runStart, 14);

    private string AddFile(string name, int daysOld)
    {
        var path = FileSystem.Path.Combine(_folder, name);
        FileSystem.File.WriteAllText(path, "entry");
        FileSystem.File.SetLastWriteTimeUtc(path, Clock.UtcNow.UtcDateTime.AddDays(-daysOld));
        return path;
    }

    [Test]
    public async Task OldLogFiles_AreDeleted()
    {
        var old = AddFile("qmm-20250101T000000Z.log", 15);
        var oldContinuation = AddFile("qmm-20250101T000000Z_001.log", 15);

        var deleted = Clean();

        await Assert.That(deleted).IsEqualTo(2);
        await Assert.That(FileSystem.File.Exists(old)).IsFalse();
        await Assert.That(FileSystem.File.Exists(oldContinuation)).IsFalse();
        await Assert.That(_logger.LatestRecord.Level).IsEqualTo(LogLevel.Information);
    }

    [Test]
    public async Task RecentLogFiles_AreKept()
    {
        var recent = AddFile("qmm-20250101T000000Z.log", 13);

        await Assert.That(Clean()).IsEqualTo(0);
        await Assert.That(FileSystem.File.Exists(recent)).IsTrue();
    }

    [Test]
    public async Task OldFilesNotMatchingThePattern_AreKept()
    {
        var notes = AddFile("qmm-notes.log", 100);
        var other = AddFile("other.log", 100);

        await Assert.That(Clean()).IsEqualTo(0);
        await Assert.That(FileSystem.File.Exists(notes)).IsTrue();
        await Assert.That(FileSystem.File.Exists(other)).IsTrue();
    }

    [Test]
    public async Task FilesOfTheCurrentRun_AreKeptEvenWhenOld()
    {
        var naming = new LogFileNaming();
        var current = AddFile(naming.FileName(_runStart), 100);
        var continuation = AddFile(naming.FileName(_runStart).Replace(".log", "_001.log", StringComparison.Ordinal), 100);

        await Assert.That(Clean()).IsEqualTo(0);
        await Assert.That(FileSystem.File.Exists(current)).IsTrue();
        await Assert.That(FileSystem.File.Exists(continuation)).IsTrue();
    }

    [Test]
    public async Task MissingFolder_IsAWarningNotAnException()
    {
        FileSystem.Directory.Delete(_folder, recursive: true);

        await Assert.That(Clean()).IsEqualTo(0);
        await Assert.That(_logger.LatestRecord.Level).IsEqualTo(LogLevel.Warning);
    }
}