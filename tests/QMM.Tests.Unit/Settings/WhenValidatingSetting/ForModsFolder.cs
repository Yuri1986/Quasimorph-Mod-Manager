using NSubstitute;

using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Settings.WhenValidatingSetting;

public class ForModsFolder : ValidatorTestBase
{
    [Test]
    public async Task ExistingWritableOverride_IsValid()
    {
        var mods = CreateFolder("mods");

        var result = Validate(SettingKey.ModsFolder, new QmmSettings { ModsFolder = mods });

        await Assert.That(result.IsValid).IsTrue();
    }

    [Test]
    public async Task DerivedFromGameFolder_IsValid()
    {
        CreateFolder("game", "Mods");

        var result = Validate(SettingKey.ModsFolder, new QmmSettings { GameFolder = PathUnderRoot("game") });

        await Assert.That(result.IsValid).IsTrue();
    }

    [Test]
    public async Task NeitherFolderSet_IsInvalid()
    {
        var result = Validate(SettingKey.ModsFolder, new QmmSettings());

        await Assert.That(result.Reason).IsEqualTo("Mods folder: not set (set the game folder first)");
    }

    [Test]
    public async Task RelativeOverride_IsInvalid()
    {
        var result = Validate(SettingKey.ModsFolder, new QmmSettings { ModsFolder = "mods" });

        await Assert.That(result.Reason).IsEqualTo("Mods folder: mods isn't an absolute path");
    }

    [Test]
    public async Task MissingFolderInExistingGameFolder_IsInvalidAndCreatable()
    {
        var game = CreateFolder("game");
        var mods = FileSystem.Path.Combine(game, "mods");

        var result = Validate(SettingKey.ModsFolder, new QmmSettings { GameFolder = game });

        await Assert.That(result.IsValid).IsFalse();
        await Assert.That(result.Reason).IsEqualTo($"Mods folder: {mods} doesn't exist");
        await Assert.That(result.CreatableFolder).IsEqualTo(mods);
    }

    [Test]
    public async Task MissingFolderWithoutParent_IsNotCreatable()
    {
        var mods = PathUnderRoot("nowhere", "mods");

        var result = Validate(SettingKey.ModsFolder, new QmmSettings { ModsFolder = mods });

        await Assert.That(result.IsValid).IsFalse();
        await Assert.That(result.CreatableFolder).IsNull();
    }

    [Test]
    public async Task ReadOnlyFolder_IsInvalid()
    {
        var mods = CreateFolder("mods");
        Probe.CanWrite(mods).Returns(false);

        var result = Validate(SettingKey.ModsFolder, new QmmSettings { ModsFolder = mods });

        await Assert.That(result.Reason).IsEqualTo($"Mods folder: {mods} isn't writable");
    }

    [Test]
    public async Task UnlistableGameFolder_IsInvalid_WithoutThrowing()
    {
        var game = CreateFolder("game");
        FileSystem.EnumerateDirectoriesFault = path => path == game ? new UnauthorizedAccessException("denied") : null;

        var result = Validate(SettingKey.ModsFolder, new QmmSettings { GameFolder = game });

        await Assert.That(result.Reason).IsEqualTo($"Mods folder: {FileSystem.Path.Combine(game, "mods")} doesn't exist");
    }
}