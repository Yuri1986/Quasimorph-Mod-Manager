using System.IO.Abstractions;

using QMM.Core.Storage.Abstractions;

namespace QMM.Core.Storage.Services;

/// <summary>
/// <see cref="IAtomicFileWriter" /> on <see cref="IFileSystem" />.
/// </summary>
public sealed class AtomicFileWriter : IAtomicFileWriter
{
    private readonly IFileSystem _fileSystem;

    public AtomicFileWriter(IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        _fileSystem = fileSystem;
    }

    /// <inheritdoc />
    public async Task WriteAsync(
        string path,
        string temporarySuffix,
        Func<Stream, CancellationToken, Task> write,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentException.ThrowIfNullOrEmpty(temporarySuffix);
        ArgumentNullException.ThrowIfNull(write);

        var temporaryPath = $"{path}{temporarySuffix}{Guid.NewGuid():N}";
        try
        {
            var stream = _fileSystem.FileStream.New(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            await using (stream.ConfigureAwait(false))
            {
                await write(stream, cancellationToken).ConfigureAwait(false);
                stream.Flush(flushToDisk: true);
            }

            _fileSystem.File.Move(temporaryPath, path, overwrite: true);
        }
        catch
        {
            DeleteQuietly(temporaryPath);
            throw;
        }
    }

    private void DeleteQuietly(string path)
    {
        try
        {
            if (_fileSystem.File.Exists(path))
            {
                _fileSystem.File.Delete(path);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The temporary file is only litter; the original error is the one that matters.
        }
    }
}