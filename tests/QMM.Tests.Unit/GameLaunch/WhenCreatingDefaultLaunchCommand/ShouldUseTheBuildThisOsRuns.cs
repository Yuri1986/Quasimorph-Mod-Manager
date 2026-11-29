using QMM.Platform.Linux.GameLaunch.Services;
using QMM.Platform.Windows.GameLaunch.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.GameLaunch.WhenCreatingDefaultLaunchCommand;

public class ShouldUseTheBuildThisOsRuns
{
    private readonly FakeFileSystem _fileSystem = new();
    private readonly string _gameFolder;

    public ShouldUseTheBuildThisOsRuns()
    {
        _gameFolder = _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "Quasimorph");
        _fileSystem.Directory.CreateDirectory(_gameFolder);
    }

    private void AddFile(string name) =>
        _fileSystem.File.WriteAllText(_fileSystem.Path.Combine(_gameFolder, name), string.Empty);

    [Test]
    public async Task OnWindows_TheExe()
    {
        AddFile("Quasimorph.exe");

        var request = new WindowsDefaultLaunchCommandProvider(_fileSystem).Create(_gameFolder);

        await Assert.That(request!.FileName).IsEqualTo(_fileSystem.Path.Combine(_gameFolder, "Quasimorph.exe"));
        await Assert.That(request.WorkingDirectory).IsEqualTo(_gameFolder);
    }

    [Test]
    public async Task OnLinux_TheNativeBuild()
    {
        AddFile("Quasimorph.x86_64");

        var request = new LinuxDefaultLaunchCommandProvider(_fileSystem).Create(_gameFolder);

        await Assert.That(request!.FileName).IsEqualTo(_fileSystem.Path.Combine(_gameFolder, "Quasimorph.x86_64"));
    }

    [Test]
    public async Task OnLinux_NothingForAWindowsBuild()
    {
        AddFile("Quasimorph.exe");

        await Assert.That(new LinuxDefaultLaunchCommandProvider(_fileSystem).Create(_gameFolder)).IsNull();
    }
}