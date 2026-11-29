using System.Globalization;

namespace QMM.Tests.Unit.Trash.WhenUsingFreedesktopTrash;

public class ForNewItem : FreedesktopTrashTestBase
{
    [Test]
    public async Task MovesItToFiles_AndWritesTheTrashInfo()
    {
        var folder = CreateModFolder("Mod");

        await Trash.MoveToTrashAsync(folder, CancellationToken.None);

        await Assert.That(FileSystem.Directory.Exists(folder)).IsFalse();
        await Assert.That(FileSystem.File.Exists(FileSystem.Path.Combine(TrashFiles("Mod"), "modmanifest.json")))
            .IsTrue();
        var lines = FileSystem.File.ReadAllLines(TrashInfo("Mod"));
        await Assert.That(lines[0]).IsEqualTo("[Trash Info]");
        await Assert.That(lines[1]).StartsWith("Path=");
        await Assert.That(lines[2]).IsEqualTo(
            "DeletionDate=" + Clock.UtcNow.ToLocalTime().ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture));
    }

    [Test]
    public async Task PercentEncodesThePath()
    {
        Skip.When(OperatingSystem.IsWindows(), "The trash info holds a POSIX path.");
        var folder = CreateModFolder("3291766133 Mod — Ä");

        await Trash.MoveToTrashAsync(folder, CancellationToken.None);

        var pathLine = FileSystem.File.ReadAllLines(TrashInfo("3291766133 Mod — Ä"))[1];
        await Assert.That(pathLine).IsEqualTo(
            "Path=" + ModsFolder + "/3291766133%20Mod%20%E2%80%94%20%C3%84");
    }

    [Test]
    public async Task UsesTheHomeFolder_WhenXdgDataHomeIsRelative()
    {
        var home = FileSystem.Path.Combine(Root, "home");
        Environment.WithVariable("XDG_DATA_HOME", "relative/data")
            .WithFolder(System.Environment.SpecialFolder.UserProfile, home);
        var folder = CreateModFolder("Mod");

        await Trash.MoveToTrashAsync(folder, CancellationToken.None);

        await Assert.That(FileSystem.Directory.Exists(
            FileSystem.Path.Combine(home, ".local", "share", "Trash", "files", "Mod"))).IsTrue();
    }
}