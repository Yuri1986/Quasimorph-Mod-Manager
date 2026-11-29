using QMM.Platform.MacOS.Trash.Services;
using QMM.Tests.Common.Host.Services;

namespace QMM.Tests.Unit.Trash.WhenUsingMacOSHomeTrash;

public class ForNameClash : TrashTestBase
{
    [Test]
    public async Task AppendsANumber_LikeFinder()
    {
        var home = FileSystem.Path.Combine(Root, "home");
        var trash = new MacOSHomeTrash(
            FileSystem,
            new FakeSystemEnvironment().WithFolder(Environment.SpecialFolder.UserProfile, home));

        await trash.MoveToTrashAsync(CreateModFolder("Mod"), CancellationToken.None);
        await trash.MoveToTrashAsync(CreateModFolder("Mod"), CancellationToken.None);

        await Assert.That(FileSystem.Directory.Exists(FileSystem.Path.Combine(home, ".Trash", "Mod"))).IsTrue();
        await Assert.That(FileSystem.Directory.Exists(FileSystem.Path.Combine(home, ".Trash", "Mod 2"))).IsTrue();
    }
}