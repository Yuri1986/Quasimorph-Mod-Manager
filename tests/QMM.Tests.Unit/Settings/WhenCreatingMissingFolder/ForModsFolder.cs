using Microsoft.Extensions.DependencyInjection;

using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Settings.WhenCreatingMissingFolder;

public class ForModsFolder : SettingsTestBase
{
    [Test]
    public async Task CreatableFolder_IsCreatedAndValid()
    {
        var game = CreateFolder("game");
        using var services = BuildServices();

        var result = services.GetRequiredService<IMissingFolderCreator>()
            .CreateFolder(new QmmSettings { GameFolder = game }, SettingKey.ModsFolder);

        await Assert.That(result.IsValid).IsTrue();
        await Assert.That(FileSystem.Directory.Exists(FileSystem.Path.Combine(game, "mods"))).IsTrue();
    }

    [Test]
    public async Task FolderWithoutParent_IsNotCreated()
    {
        var game = PathUnderRoot("missing-game");
        using var services = BuildServices();

        var result = services.GetRequiredService<IMissingFolderCreator>()
            .CreateFolder(new QmmSettings { GameFolder = game }, SettingKey.ModsFolder);

        await Assert.That(result.IsValid).IsFalse();
        await Assert.That(FileSystem.Directory.Exists(game)).IsFalse();
    }

    [Test]
    public async Task UnsavedSettings_AreUsedInsteadOfTheSavedOnes()
    {
        var saved = CreateFolder("saved-game");
        WriteGameFolder(saved);
        var game = CreateFolder("unsaved-game");
        using var services = BuildServices();
        var draft = new QmmSettings { GameFolder = game };

        var result = services.GetRequiredService<IMissingFolderCreator>().CreateFolder(draft, SettingKey.ModsFolder);

        await Assert.That(result.IsValid).IsTrue();
        await Assert.That(FileSystem.Directory.Exists(FileSystem.Path.Combine(game, "mods"))).IsTrue();
        await Assert.That(FileSystem.Directory.Exists(FileSystem.Path.Combine(saved, "mods"))).IsFalse();
    }

    private void WriteGameFolder(string game) =>
        WriteSettingsFile($$"""{ "schemaVersion": 1, "gameFolder": {{System.Text.Json.JsonSerializer.Serialize(game)}} }""");
}