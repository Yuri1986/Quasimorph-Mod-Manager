using QMM.Core.Settings.Models;
using QMM.Core.Settings.Services;

namespace QMM.Tests.Unit.Settings.WhenResolvingModsFolder;

public class ForUnlistableGameFolder : SettingsTestBase
{
    public static IEnumerable<Func<Exception>> Faults()
    {
        yield return () => new UnauthorizedAccessException("denied");
        yield return () => new IOException("locked");
    }

    [Test]
    [MethodDataSource(nameof(Faults))]
    public async Task TheExactPathIsReturned(Exception fault)
    {
        var game = CreateFolder("game");
        FileSystem.EnumerateDirectoriesFault = path => path == game ? fault : null;

        var resolved = new ModsFolderResolver(FileSystem).Resolve(new QmmSettings { GameFolder = game });

        await Assert.That(resolved).IsEqualTo(FileSystem.Path.Combine(game, "mods"));
    }
}