using QMM.Platform.Windows.SteamCmd.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.SteamCmd.WhenMarkingFileExecutable;

// The Windows marker only checks that the file exists, so it runs on every OS with a fake file system.
public class ForWindows
{
    private readonly FakeFileSystem _fileSystem = new();
    private readonly string _file;

    public ForWindows()
    {
        _file = _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "steamcmd", "steamcmd.exe");
        _fileSystem.Directory.CreateDirectory(_fileSystem.Path.GetDirectoryName(_file)!);
    }

    [Test]
    public async Task AnExistingFileIsAccepted()
    {
        _fileSystem.File.WriteAllText(_file, string.Empty);

        await Assert.That(() => new WindowsExecutableFileMarker(_fileSystem).MarkExecutable(_file)).ThrowsNothing();
    }

    [Test]
    public async Task AMissingFileThrows()
    {
        var exception = await Assert.That(() => new WindowsExecutableFileMarker(_fileSystem).MarkExecutable(_file))
            .Throws<FileNotFoundException>();

        await Assert.That(exception!.FileName).IsEqualTo(_file);
    }
}