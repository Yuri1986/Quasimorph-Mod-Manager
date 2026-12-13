using System.Diagnostics;
using System.IO.Abstractions;

using QMM.Core.Processes.Services;
using QMM.Core.Shell.Exceptions;
using QMM.Core.Shell.Models;
using QMM.Core.Shell.Services;
using QMM.Platform.Shared.Processes.Services;
using QMM.Tests.Integration.Processes;

namespace QMM.Tests.Integration.Shell.WhenOpeningFolder;

// Like xdg-open starting a browser: the opener exits, the program it started keeps running.
public class ForOpenerLeavingABackgroundProcess : ProcessTestBase
{
    private static readonly ShellLauncherOptions LongWait = new(TimeSpan.FromSeconds(30));

    [Before(Test)]
    public void SkipOnWindows() => Skip.When(OperatingSystem.IsWindows(), "Uses a POSIX shell as the opener.");

    [Test]
    public async Task TheCallReturnsWhenTheOpenerExits()
    {
        var opener = OpenerRuns($"sleep 30 & echo $! > '{PidFile}'");
        var stopwatch = Stopwatch.StartNew();

        await CreateLauncher(opener).OpenFolderAsync(Folder, CancellationToken.None);

        await Assert.That(stopwatch.Elapsed).IsLessThan(TimeSpan.FromSeconds(15));
        await Assert.That(File.Exists(PidFile)).IsTrue();
    }

    [Test]
    public async Task TheOpenersErrorCodeIsReported()
    {
        var opener = OpenerRuns($"sleep 30 & echo $! > '{PidFile}'; exit 3");
        var stopwatch = Stopwatch.StartNew();

        var exception = await Assert.That(() => CreateLauncher(opener).OpenFolderAsync(Folder, CancellationToken.None))
            .Throws<ShellLaunchException>();

        await Assert.That(exception!.Message).Contains("exit code 3");
        await Assert.That(stopwatch.Elapsed).IsLessThan(TimeSpan.FromSeconds(15));
    }

    // An executable script stands in for the opener; it gets the folder as its argument and ignores it.
    private ShellOpener OpenerRuns(string script)
    {
        var file = Path.Combine(Folder, "opener.sh");
        File.WriteAllText(file, "#!/bin/sh\n" + script + "\n");
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(file, File.GetUnixFileMode(file) | UnixFileMode.UserExecute);
        }

        return new ShellOpener(file, ExitCodeIsReliable: true);
    }

    private static ShellLauncher CreateLauncher(ShellOpener opener) =>
        new(
            opener,
            new UrlOpener(opener.FileName, LeadingArgument: null, opener.ExitCodeIsReliable),
            new EarlyExitWatcher(new SystemProcessStarter(), TimeProvider.System), new FileSystem(), LongWait);
}