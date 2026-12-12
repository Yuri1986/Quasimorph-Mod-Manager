using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Secrets.Abstractions;
using QMM.Core.Storage.Services;

namespace QMM.Platform.Shared.Secrets.Services;

/// <summary>
/// <see cref="ISecretStore" /> that keeps each secret as a file in <c>&lt;AppData&gt;/secrets</c>. A value is written
/// to a temporary file named as <see cref="AtomicFileWriter" /> names its own
/// (<c>&lt;file&gt;.qmm-tmp-&lt;random&gt;</c>, <see cref="AtomicFileWriter.TemporarySuffix" />) and then moved over the
/// old file, so a failed write never leaves half a secret; the temporary file of a failed write is deleted, and ones
/// left by a write that was cut off (a crash) are deleted by the next write. The OS classes supply only how the value is
/// protected on disk: encryption, file permissions and the file name.
/// </summary>
/// <remarks>
/// It doesn't write through <see cref="QMM.Core.Storage.Abstractions.IAtomicFileWriter" />: that writer creates the
/// temporary file itself with the default permissions (on Linux usually <c>0644</c>, which the moved file keeps), while
/// the Linux store must create it as <c>0600</c> so the secret is never readable by others; and its interface is async
/// while <see cref="ISecretStore" /> is not. Only the temporary-file suffix is taken from its one home.
/// </remarks>
public abstract class FileSecretStoreBase : ISecretStore
{
    private readonly IAppDataPaths _paths;
    private readonly ILogger _logger;

    protected FileSecretStoreBase(IFileSystem fileSystem, IAppDataPaths paths, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(logger);
        FileSystem = fileSystem;
        _paths = paths;
        _logger = logger;
    }

    /// <summary>
    /// The file system the secrets are kept on.
    /// </summary>
    protected IFileSystem FileSystem { get; }

    /// <summary>
    /// Appended to the secret's name to give its file name. Empty by default.
    /// </summary>
    protected virtual string FileExtension => string.Empty;

    /// <inheritdoc />
    public string? Get(string name)
    {
        var file = FilePath(name);
        try
        {
            return FileSystem.File.Exists(file) ? ReadValue(file) : null;
        }
        catch (Exception exception) when (IsReadFailure(exception))
        {
            _logger.LogWarning(exception, "Couldn't read the stored secret {SecretName}", name);
            return null;
        }
    }

    /// <inheritdoc />
    public void Set(string name, string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var file = FilePath(name);
        var folder = FileSystem.Path.GetDirectoryName(file)!;
        CreateFolder(folder);
        DeleteLeftoverTemporaryFiles(folder, FileSystem.Path.GetFileName(file));
        var temp = $"{file}{AtomicFileWriter.TemporarySuffix}{Guid.NewGuid():N}";
        try
        {
            WriteNewFile(temp, value);
            FileSystem.File.Move(temp, file, overwrite: true);
        }
        catch
        {
            DeleteAfterFailedWrite(temp);
            throw;
        }

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Stored the secret {SecretName}", name);
        }
    }

    /// <inheritdoc />
    public void Delete(string name)
    {
        var file = FilePath(name);
        if (FileSystem.File.Exists(file))
        {
            FileSystem.File.Delete(file);
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Deleted the secret {SecretName}", name);
            }
        }
    }

    /// <summary>
    /// Reads and unprotects the value in the existing <paramref name="file" />.
    /// </summary>
    protected abstract string ReadValue(string file);

    /// <summary>
    /// Creates <paramref name="file" />, which doesn't exist, with <paramref name="value" /> protected.
    /// </summary>
    protected abstract void WriteNewFile(string file, string value);

    /// <summary>
    /// Creates the secrets folder if needed. By default with the OS's default permissions.
    /// </summary>
    protected virtual void CreateFolder(string folder) => FileSystem.Directory.CreateDirectory(folder);

    /// <summary>
    /// Whether <paramref name="exception" /> from <see cref="ReadValue" /> means the value can't be read, so
    /// <see cref="Get" /> logs it and returns <see langword="null" />. By default I/O and access errors.
    /// </summary>
    protected virtual bool IsReadFailure(Exception exception) =>
        exception is IOException or UnauthorizedAccessException;

    // Temporary files of this secret that a write cut off (a crash) left behind. Best effort: a folder that can't be
    // listed just now never stops the write, and the next write tries again.
    private void DeleteLeftoverTemporaryFiles(string folder, string fileName)
    {
        try
        {
            foreach (var leftover in FileSystem.Directory.EnumerateFiles(folder, fileName + AtomicFileWriter.TemporarySuffix + "*"))
            {
                DeleteQuietly(leftover);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug(exception, "Couldn't look for leftover temporary secret files in {Folder}", folder);
            }
        }
    }

    // The temporary file of a write that failed. Whatever the delete throws, the write's own error is the one the
    // caller sees, so nothing from here may replace it.
    private void DeleteAfterFailedWrite(string temp)
    {
        try
        {
            DeleteQuietly(temp);
        }
        catch (Exception exception)
        {
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug(exception, "Couldn't delete the temporary secret file {TemporaryFile} of a failed write", temp);
            }
        }
    }

    private void DeleteQuietly(string path)
    {
        try
        {
            if (FileSystem.File.Exists(path))
            {
                FileSystem.File.Delete(path);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // A temporary file is only litter, and its name is random, so it never blocks a write; the original error
            // (if any) is the one that matters.
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug(exception, "Couldn't delete the temporary secret file {TemporaryFile}", path);
            }
        }
    }

    private string FilePath(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return FileSystem.Path.Combine(_paths.SecretsFolder, name + FileExtension);
    }
}