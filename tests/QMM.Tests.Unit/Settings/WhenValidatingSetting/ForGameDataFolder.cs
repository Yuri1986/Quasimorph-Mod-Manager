using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Settings.WhenValidatingSetting;

public class ForGameDataFolder : ValidatorTestBase
{
    [Test]
    [Arguments("modprefs.json")]
    [Arguments("Player.log")]
    public async Task FolderWithGameFile_IsValid(string file)
    {
        var data = CreateFolder("data");
        CreateFile(data, file);

        var result = Validate(SettingKey.GameDataFolder, new QmmSettings { GameDataFolder = data });

        await Assert.That(result.IsValid).IsTrue();
    }

    [Test]
    public async Task NotSet_IsInvalid()
    {
        var result = Validate(SettingKey.GameDataFolder, new QmmSettings());

        await Assert.That(result.Reason).IsEqualTo("Game data folder: not set");
    }

    [Test]
    public async Task MissingFolder_IsInvalid()
    {
        var data = PathUnderRoot("data");

        var result = Validate(SettingKey.GameDataFolder, new QmmSettings { GameDataFolder = data });

        await Assert.That(result.Reason).IsEqualTo($"Game data folder: {data} doesn't exist");
    }

    [Test]
    public async Task FolderWithoutGameFiles_IsInvalid()
    {
        var data = CreateFolder("data");
        CreateFile(data, "slot_1.dat");

        var result = Validate(SettingKey.GameDataFolder, new QmmSettings { GameDataFolder = data });

        await Assert.That(result.Reason).IsEqualTo($"Game data folder: {data} contains neither modprefs.json nor Player.log");
    }
}