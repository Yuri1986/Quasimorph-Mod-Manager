namespace QMM.Tests.Unit.Shell.WhenOpeningFolder;

public class ForMissingFolder : ShellLauncherTestBase
{
    [Test]
    public async Task ThrowsDirectoryNotFound_WithoutRunningAnything()
    {
        await Assert.That(() => Linux.OpenFolderAsync(FileSystem.Path.Combine(Folder, "gone"), CancellationToken.None))
            .Throws<DirectoryNotFoundException>();

        await Assert.That(Starter.Requests).IsEmpty();
    }
}