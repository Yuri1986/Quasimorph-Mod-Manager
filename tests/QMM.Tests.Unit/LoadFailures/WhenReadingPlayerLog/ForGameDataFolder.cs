using QMM.Core.LoadFailures.Services;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.LoadFailures.WhenReadingPlayerLog;

public class ForGameDataFolder
{
    private readonly FakeFileSystem _fileSystem = new();
    private readonly FakeSettingsMonitor _settings = new();
    private readonly string _folder;

    public ForGameDataFolder()
    {
        _folder = _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "game-data");
        _fileSystem.Directory.CreateDirectory(_folder);
        _settings.CurrentValue.GameDataFolder = _folder;
    }

    private PlayerLogReader Reader => new(_fileSystem, _settings, new PlayerLogParser(new FixedAppDataLocation(Path.GetTempPath())));

    [Test]
    public async Task TheFailures_AreReadWithTheLogsTime()
    {
        var path = _fileSystem.Path.Combine(_folder, "Player.log");
        _fileSystem.File.WriteAllText(path, "Failed init mod in Mods\\MCM directory, reason: broken\n");
        var written = new DateTime(2026, 11, 29, 14, 2, 0, DateTimeKind.Utc);
        _fileSystem.File.SetLastWriteTimeUtc(path, written);

        var report = await Reader.ReadAsync();

        await Assert.That(report!.LoggedAt).IsEqualTo(new DateTimeOffset(written));
        await Assert.That(report.Failures.Single().Folder).IsEqualTo("MCM");
        await Assert.That(report.Path).IsEqualTo(path);
    }

    [Test]
    public async Task NoLog_GivesNull()
    {
        await Assert.That(await Reader.ReadAsync()).IsNull();
    }

    [Test]
    public async Task NoGameDataFolder_GivesNull()
    {
        _settings.CurrentValue.GameDataFolder = string.Empty;

        await Assert.That(await Reader.ReadAsync()).IsNull();
    }
}