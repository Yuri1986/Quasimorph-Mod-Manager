using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using QMM.Core.ModPrefs.Services;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.Storage.Services;
using QMM.Tests.Common.Time.Services;

using TUnit.Assertions.Enums;

namespace QMM.Tests.Unit.ModPrefs.WhenBackingUpModPrefs;

/// <summary>
/// Spec "Writing modprefs.json": the backup is named by the UTC time and only the last 10 are kept.
/// </summary>
public class ForExistingFile
{
    private const string Content = """{ "Order": ["A"] }""";

    private readonly FakeFileSystem _fileSystem = new();
    private readonly FakeClock _clock = new();
    private readonly FakeLogger<ModPrefsBackup> _logger = new();
    private readonly string _folder;
    private readonly string _file;

    public ForExistingFile()
    {
        _folder = _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "game-data");
        _fileSystem.Directory.CreateDirectory(_folder);
        _file = _fileSystem.Path.Combine(_folder, ModPrefsStore.FileName);
        _fileSystem.File.WriteAllText(_file, Content);
    }

    [Test]
    public async Task TheCopy_IsNamedByTheUtcTime()
    {
        CreateBackup().Create(_file);

        var backup = _fileSystem.Path.Combine(_folder, "modprefs.json.qmm-20260102-030405.bak");
        await Assert.That(_fileSystem.File.ReadAllText(backup)).IsEqualTo(Content);
        await Assert.That(_fileSystem.File.ReadAllText(_file)).IsEqualTo(Content);
    }

    [Test]
    public async Task ATakenName_GetsACounter()
    {
        var backup = CreateBackup();

        backup.Create(_file);
        backup.Create(_file);

        await Assert.That(BackupNames()).IsEquivalentTo(
            ["modprefs.json.qmm-20260102-030405.bak", "modprefs.json.qmm-20260102-030405_1.bak"],
            CollectionOrdering.Matching);
    }

    [Test]
    public async Task OnlyTheNewestBackups_AreKept_AndOtherFilesStay()
    {
        var otherFile = _fileSystem.Path.Combine(_folder, "slot_1.dat");
        _fileSystem.File.WriteAllText(otherFile, "save");
        var backup = CreateBackup();

        for (var i = 0; i < ModPrefsBackup.BackupsKept + 2; i++)
        {
            backup.Create(_file);
            _clock.Advance(TimeSpan.FromMinutes(1));
        }

        var names = BackupNames();
        await Assert.That(names.Count).IsEqualTo(ModPrefsBackup.BackupsKept);
        await Assert.That(names[0]).IsEqualTo("modprefs.json.qmm-20260102-030605.bak");
        await Assert.That(_fileSystem.File.Exists(otherFile)).IsTrue();
    }

    [Test]
    public async Task AStaleBackupThatCantBeDeleted_IsLoggedAndLeft()
    {
        var stale = _fileSystem.Path.Combine(_folder, "modprefs.json.qmm-20250101-000000.bak");
        _fileSystem.File.WriteAllText(stale, Content);
        for (var i = 1; i < ModPrefsBackup.BackupsKept; i++)
        {
            _fileSystem.File.WriteAllText(
                _fileSystem.Path.Combine(_folder, $"modprefs.json.qmm-20250101-0000{i:00}.bak"),
                Content);
        }

        _fileSystem.DeleteFault = path => path == stale ? new IOException("Simulated locked backup.") : null;

        CreateBackup().Create(_file);

        await Assert.That(_fileSystem.File.Exists(stale)).IsTrue();
        await Assert.That(BackupNames()).Contains("modprefs.json.qmm-20260102-030405.bak");
        await Assert.That(_logger.LatestRecord.Level).IsEqualTo(LogLevel.Warning);
    }

    [Test]
    public async Task BackupsThatCantBeListed_AreLoggedAndTheCopyStays()
    {
        _fileSystem.EnumerateFilesFault = _ => new UnauthorizedAccessException("Simulated denied listing.");

        CreateBackup().Create(_file);

        _fileSystem.EnumerateFilesFault = null;
        await Assert.That(BackupNames()).IsEquivalentTo(["modprefs.json.qmm-20260102-030405.bak"]);
        await Assert.That(_logger.LatestRecord.Level).IsEqualTo(LogLevel.Warning);
    }

    [Test]
    public async Task AFailedCopy_Throws()
    {
        _fileSystem.File.Delete(_file);

        await Assert.That(() => CreateBackup().Create(_file)).Throws<FileNotFoundException>();
    }

    private ModPrefsBackup CreateBackup() => new(_fileSystem, _clock, new FreePathFinder(_fileSystem), _logger);

    private List<string> BackupNames() =>
        [.. _fileSystem.Directory.GetFiles(_folder, "*.bak")
            .Select(path => _fileSystem.Path.GetFileName(path))
            .Order(StringComparer.Ordinal)];
}