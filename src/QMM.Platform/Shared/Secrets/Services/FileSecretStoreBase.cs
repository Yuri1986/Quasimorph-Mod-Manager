using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Secrets.Abstractions;

namespace QMM.Platform.Shared.Secrets.Services;

/// <summary>
/// <see cref="ISecretStore" /> that keeps each secret as a file in <c>&lt;AppData&gt;/secrets</c>. A value is written
/// to <c>&lt;file&gt;.tmp</c> and then moved over the old file, so a failed write never leaves half a secret. The OS
/// classes supply only how the value is protected on disk: encryption, file permissions and the file name.
/// </summary>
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
        CreateFolder(FileSystem.Path.GetDirectoryName(file)!);
        var temp = file + ".tmp";
        if (FileSystem.File.Exists(temp))
        {
            FileSystem.File.Delete(temp);
        }

        WriteNewFile(temp, value);
        FileSystem.File.Move(temp, file, overwrite: true);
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

    private string FilePath(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return FileSystem.Path.Combine(_paths.Root, "secrets", name + FileExtension);
    }
}