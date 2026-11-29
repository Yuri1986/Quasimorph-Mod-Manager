using QMM.Core.Settings.Models;
using QMM.Core.Settings.Services;

namespace QMM.Tests.Unit.Settings.WhenResolvingModsFolder;

public class ForDerivedFolder : SettingsTestBase
{
    [Test]
    public async Task OverrideWins()
    {
        var resolved = new ModsFolderResolver(FileSystem).Resolve(new QmmSettings { GameFolder = Root, ModsFolder = AppData });

        await Assert.That(resolved).IsEqualTo(AppData);
    }

    [Test]
    public async Task ExistingFolderIsMatchedCaseInsensitively()
    {
        var game = CreateFolder("game");
        var mods = CreateFolder("game", "MODS");

        var resolved = new ModsFolderResolver(FileSystem).Resolve(new QmmSettings { GameFolder = game });

        // On a case-insensitive file system (Windows, macOS) "<game>/mods" already is that folder.
        await Assert.That(FileSystem.Directory.Exists(resolved)).IsTrue();
        await Assert.That(string.Equals(resolved, mods, StringComparison.OrdinalIgnoreCase)).IsTrue();
    }

    [Test]
    public async Task WithoutFolder_LowercaseModsIsUsed()
    {
        var game = CreateFolder("game");

        var resolved = new ModsFolderResolver(FileSystem).Resolve(new QmmSettings { GameFolder = game });

        await Assert.That(resolved).IsEqualTo(FileSystem.Path.Combine(game, "mods"));
    }

    [Test]
    public async Task WithoutGameFolder_NothingIsResolved()
    {
        var resolved = new ModsFolderResolver(FileSystem).Resolve(new QmmSettings());

        await Assert.That(resolved).IsNull();
    }
}