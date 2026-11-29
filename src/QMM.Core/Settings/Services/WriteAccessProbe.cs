using System.IO.Abstractions;

using QMM.Core.Settings.Abstractions;

namespace QMM.Core.Settings.Services;

/// <summary>
/// <see cref="IWriteAccessProbe" /> that creates and deletes a small temporary file.
/// </summary>
public sealed class WriteAccessProbe : IWriteAccessProbe
{
    private readonly IFileSystem _fileSystem;

    public WriteAccessProbe(IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        _fileSystem = fileSystem;
    }

    /// <inheritdoc />
    public bool CanWrite(string folder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);

        var probe = _fileSystem.Path.Combine(folder, $".qmm-write-test-{Guid.NewGuid():N}");
        try
        {
            _fileSystem.File.WriteAllBytes(probe, []);
            _fileSystem.File.Delete(probe);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }
}