using System.Diagnostics;
using System.IO.Abstractions;

using NSubstitute;

using QMM.Core.Processes.Models;
using QMM.Core.Processes.Services;
using QMM.Core.Shell.Abstractions;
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

    private readonly IShellOpenCommandFactory _commands = Substitute.For<IShellOpenCommandFactory>();

    [Before(Test)]
    public void SkipOnWindows() => Skip.When(OperatingSystem.IsWindows(), "Uses a POSIX shell as the opener.");

    [Test]
    public async Task TheCallReturnsWhenTheOpenerExits()
    {
        OpenerRuns($"sleep 30 & echo $! > '{PidFile}'");
        var stopwatch = Stopwatch.StartNew();

        await CreateLauncher().OpenFolderAsync(Folder, CancellationToken.None);

        await Assert.That(stopwatch.Elapsed).IsLessThan(TimeSpan.FromSeconds(15));
        await Assert.That(File.Exists(PidFile)).IsTrue();
    }

    [Test]
    public async Task TheOpenersErrorCodeIsReported()
    {
        OpenerRuns($"sleep 30 & echo $! > '{PidFile}'; exit 3");
        var stopwatch = Stopwatch.StartNew();

        var exception = await Assert.That(() => CreateLauncher().OpenFolderAsync(Folder, CancellationToken.None))
            .Throws<ShellLaunchException>();

        await Assert.That(exception!.Message).Contains("exit code 3");
        await Assert.That(stopwatch.Elapsed).IsLessThan(TimeSpan.FromSeconds(15));
    }

    private void OpenerRuns(string script) =>
        _commands.Create(Arg.Any<string>())
            .Returns(new ShellOpenCommand(new ProcessRequest("sh", ["-c", script]), ExitCodeIsReliable: true));

    private ShellLauncher CreateLauncher() =>
        new(_commands, new EarlyExitWatcher(new SystemProcessStarter(), TimeProvider.System), new FileSystem(), LongWait);
}