using QMM.Core.Storage.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.Storage.WhenWritingFileAtomically;

public class ForAtomicFileWriter
{
    private readonly FakeFileSystem _fileSystem = new();
    private readonly string _folder;
    private readonly string _path;

    public ForAtomicFileWriter()
    {
        _folder = _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "qmm-atomic");
        _fileSystem.Directory.CreateDirectory(_folder);
        _path = _fileSystem.Path.Combine(_folder, "data.json");
    }

    private AtomicFileWriter Writer => new(_fileSystem);

    [Test]
    public async Task TheContent_ReplacesTheFile()
    {
        _fileSystem.File.WriteAllText(_path, "old");

        await Writer.WriteAsync(_path, ".tmp-", (stream, token) => stream.WriteAsync("new"u8.ToArray(), token).AsTask());

        await Assert.That(_fileSystem.File.ReadAllText(_path)).IsEqualTo("new");
        await Assert.That(_fileSystem.Directory.GetFiles(_folder)).IsEquivalentTo([_path]);
    }

    [Test]
    public async Task TheTemporaryFile_CarriesTheGivenSuffix()
    {
        string? temporaryName = null;

        await Writer.WriteAsync(_path, ".qmm-tmp-", (stream, _) =>
        {
            temporaryName = _fileSystem.Directory.GetFiles(_folder).Select(_fileSystem.Path.GetFileName).Single();
            return Task.CompletedTask;
        });

        await Assert.That(temporaryName).StartsWith("data.json.qmm-tmp-");
    }

    [Test]
    public async Task AFailedWrite_KeepsTheFile_AndRemovesTheTemporaryFile()
    {
        _fileSystem.File.WriteAllText(_path, "old");

        await Assert.That(() => Writer.WriteAsync(_path, ".tmp-", (_, _) => throw new InvalidOperationException("Simulated.")))
            .Throws<InvalidOperationException>();

        await Assert.That(_fileSystem.File.ReadAllText(_path)).IsEqualTo("old");
        await Assert.That(_fileSystem.Directory.GetFiles(_folder)).IsEquivalentTo([_path]);
    }

    [Test]
    public async Task AFailedDeleteOfTheTemporaryFile_DoesNotHideTheOriginalError()
    {
        _fileSystem.MoveFault = (_, destination) => destination == _path ? new IOException("Simulated crash.") : null;
        _fileSystem.DeleteFault = _ => new IOException("Simulated locked file.");

        await Assert.That(() => Writer.WriteAsync(_path, ".tmp-", (stream, token) => stream.WriteAsync("new"u8.ToArray(), token).AsTask()))
            .Throws<IOException>()
            .WithMessage("Simulated crash.");
    }
}