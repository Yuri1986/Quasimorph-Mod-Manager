using QMM.Core.Settings.Models;
using QMM.Core.Settings.Services;

namespace QMM.Tests.Unit.Settings.WhenResolvingModsFolder;

public class ForExistingFolder : SettingsTestBase
{
    [Test]
    public async Task AnExistingFolder_IsReturned()
    {
        var game = CreateFolder("game");
        var mods = CreateFolder("game", "mods");

        var resolved = new ModsFolderResolver(FileSystem).ResolveExisting(new QmmSettings { GameFolder = game });

        await Assert.That(resolved).IsEqualTo(mods);
    }

    [Test]
    public async Task AMissingFolder_ThrowsWithItsPath()
    {
        var game = CreateFolder("game");
        var mods = FileSystem.Path.Combine(game, "mods");

        await Assert.That(() => new ModsFolderResolver(FileSystem).ResolveExisting(new QmmSettings { GameFolder = game }))
            .Throws<DirectoryNotFoundException>()
            .WithMessage($"The mods folder {mods} doesn't exist.");
    }

    [Test]
    public async Task WithoutFolders_Throws()
    {
        await Assert.That(() => new ModsFolderResolver(FileSystem).ResolveExisting(new QmmSettings()))
            .Throws<DirectoryNotFoundException>()
            .WithMessage("The mods folder  doesn't exist.");
    }
}