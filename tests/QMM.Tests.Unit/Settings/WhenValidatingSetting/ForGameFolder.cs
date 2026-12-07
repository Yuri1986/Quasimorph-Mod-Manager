using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Settings.WhenValidatingSetting;

public class ForGameFolder : ValidatorTestBase
{
    [Test]
    public async Task WindowsBuildIsValid()
    {
        CreateFolder("game", "Quasimorph_Data");
        CreateFile(PathUnderRoot("game"), "Quasimorph.exe");

        var result = Validate(SettingKey.GameFolder, new QmmSettings { GameFolder = PathUnderRoot("game") });

        await Assert.That(result.IsValid).IsTrue();
        await Assert.That(result.Reason).IsNull();
    }

    [Test]
    public async Task NativeLinuxBuildIsValid()
    {
        CreateFolder("game", "Quasimorph_Data");
        CreateFile(PathUnderRoot("game"), "Quasimorph.x86_64");

        var result = Validate(SettingKey.GameFolder, new QmmSettings { GameFolder = PathUnderRoot("game") });

        await Assert.That(result.IsValid).IsTrue();
    }

    [Test]
    public async Task MacBundle_IsInvalid()
    {
        // macOS isn't supported (ADR 0009), so a Quasimorph.app bundle alone isn't a game folder.
        CreateFolder("game", "Quasimorph.app");

        var result = Validate(SettingKey.GameFolder, new QmmSettings { GameFolder = PathUnderRoot("game") });

        await Assert.That(result.IsValid).IsFalse();
    }

    [Test]
    public async Task NotSet_IsInvalid()
    {
        var result = Validate(SettingKey.GameFolder, new QmmSettings());

        await Assert.That(result.IsValid).IsFalse();
        await Assert.That(result.Reason).IsEqualTo("Game folder: not set");
    }

    [Test]
    public async Task RelativePath_IsInvalid()
    {
        var result = Validate(SettingKey.GameFolder, new QmmSettings { GameFolder = "game" });

        await Assert.That(result.Reason).IsEqualTo("Game folder: game isn't an absolute path");
    }

    [Test]
    public async Task MissingFolder_IsInvalid()
    {
        var game = PathUnderRoot("game");

        var result = Validate(SettingKey.GameFolder, new QmmSettings { GameFolder = game });

        await Assert.That(result.Reason).IsEqualTo($"Game folder: {game} doesn't exist");
    }

    [Test]
    public async Task ExecutableWithoutDataFolder_IsInvalid()
    {
        var game = CreateFolder("game");
        CreateFile(game, "Quasimorph.exe");

        var result = Validate(SettingKey.GameFolder, new QmmSettings { GameFolder = game });

        await Assert.That(result.Reason).IsEqualTo($"Game folder: {game} doesn't contain Quasimorph_Data with Quasimorph.exe or Quasimorph.x86_64");
    }

    [Test]
    public async Task DataFolderWithoutExecutable_IsInvalid()
    {
        CreateFolder("game", "Quasimorph_Data");

        var result = Validate(SettingKey.GameFolder, new QmmSettings { GameFolder = PathUnderRoot("game") });

        await Assert.That(result.IsValid).IsFalse();
    }
}