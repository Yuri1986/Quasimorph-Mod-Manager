using QMM.Core.Processes.Models;

namespace QMM.Tests.Unit.Shell.WhenOpeningLogFile;

public class ForLogFile : ShellLauncherTestBase
{
    [Test]
    [Arguments("Player.log")]
    [Arguments("notes.TXT")]
    public async Task RunsTheOsOpener_WithTheFullPath(string name)
    {
        var path = FileSystem.Path.Combine(Folder, name);
        FileSystem.File.WriteAllText(path, "log");
        Starter.Enqueue(0);

        await Linux.OpenLogFileAsync(path, CancellationToken.None);

        await Assert.That(Starter.Requests[0]).IsEquivalentTo(new ProcessRequest("xdg-open", [path]));
    }

    [Test]
    public async Task ThrowsFileNotFound_WithoutRunningAnything()
    {
        await Assert.That(() => Linux.OpenLogFileAsync(FileSystem.Path.Combine(Folder, "gone.log"), CancellationToken.None))
            .Throws<FileNotFoundException>();

        await Assert.That(Starter.Requests).IsEmpty();
    }

    [Test]
    [Arguments("setup.exe")]
    [Arguments("script.sh")]
    [Arguments("Player")]
    public async Task RefusesOtherFiles_WithoutRunningAnything(string name)
    {
        var path = FileSystem.Path.Combine(Folder, name);
        FileSystem.File.WriteAllText(path, "x");

        await Assert.That(() => Linux.OpenLogFileAsync(path, CancellationToken.None)).Throws<ArgumentException>();

        await Assert.That(Starter.Requests).IsEmpty();
    }
}