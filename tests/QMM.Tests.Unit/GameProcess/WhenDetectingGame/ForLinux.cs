using System.IO.Abstractions.TestingHelpers;
using System.Text;

using QMM.Core.GameProcess.Services;
using QMM.Platform.Linux.GameProcess.Services;
using QMM.Tests.Common.Processes.Services;

namespace QMM.Tests.Unit.GameProcess.WhenDetectingGame;

// The detector reads /proc through IFileSystem, so the tests use a fixture tree in MockFileSystem. MockFileSystem on
// Windows refuses the rooted POSIX path /proc, so these tests run on Linux and macOS only.
public class ForLinux
{
    [Before(Test)]
    public void SkipOnWindows() => Skip.When(OperatingSystem.IsWindows(), "/proc is a POSIX path.");

    private static readonly string[] DefaultNames = ["Quasimorph.exe", "Quasimorph"];

    private readonly MockFileSystem _fileSystem = new();

    [Test]
    public async Task FindsTheNativeProcessByName()
    {
        var processes = new FakeRunningProcessList().With(7, "bash").With(1234, "Quasimorph");

        var game = await Detector(processes).FindRunningGameAsync(DefaultNames, CancellationToken.None);

        await Assert.That(game?.Id).IsEqualTo(1234);
    }

    [Test]
    public async Task FindsAWineProcess_FromItsCommandLine()
    {
        var processes = new FakeRunningProcessList().With(7, "bash").With(4321, "wine64-preload");
        AddProcess(7, "/bin/bash", "--login");
        AddProcess(4321, @"Z:\home\player\Games\Heroic\Quasimorph\Quasimorph.exe", "-screen-fullscreen", "1");
        AddProcess(99, "/usr/bin/grep", "Quasimorph");

        var game = await Detector(processes).FindRunningGameAsync(DefaultNames, CancellationToken.None);

        await Assert.That(game).IsEqualTo(new Core.Processes.Models.RunningProcessInfo(4321, "wine64-preload"));
    }

    [Test]
    public async Task SkipsFoldersThatAreNotProcesses()
    {
        _fileSystem.AddFile(_fileSystem.Path.Combine(ProcFolder, "self", "cmdline"), new MockFileData("Quasimorph.exe\0"));
        _fileSystem.AddDirectory(_fileSystem.Path.Combine(ProcFolder, "sys"));

        var game = await Detector(new FakeRunningProcessList()).FindRunningGameAsync(DefaultNames, CancellationToken.None);

        await Assert.That(game).IsNull();
    }

    [Test]
    public async Task ReturnsNull_WhenProcIsMissing()
    {
        var game = await Detector(new FakeRunningProcessList()).FindRunningGameAsync(DefaultNames, CancellationToken.None);

        await Assert.That(game).IsNull();
    }

    private const string ProcFolder = "/proc";

    private LinuxGameProcessDetector Detector(FakeRunningProcessList processes) =>
        new(processes, new GameProcessMatcher(), _fileSystem);

    private void AddProcess(int id, params string[] arguments)
    {
        var content = string.Concat(arguments.Select(argument => argument + "\0"));
        _fileSystem.AddFile(
            _fileSystem.Path.Combine(ProcFolder, id.ToString(System.Globalization.CultureInfo.InvariantCulture), "cmdline"),
            new MockFileData(Encoding.UTF8.GetBytes(content)));
    }
}