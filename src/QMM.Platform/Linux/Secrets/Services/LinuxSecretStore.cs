using System.IO.Abstractions;
using System.Runtime.Versioning;
using System.Text;

using Microsoft.Extensions.Logging;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Secrets.Abstractions;

namespace QMM.Platform.Linux.Secrets.Services;

/// <summary>
/// <see cref="ISecretStore" /> on Linux: each secret is a file <c>&lt;AppData&gt;/secrets/&lt;name&gt;</c> that only
/// the user can read and write (<c>0600</c>, in a <c>0700</c> folder). It is written to a temporary file created with
/// those permissions and then moved over the old one, so the value is never readable by others, even briefly.
/// </summary>
[UnsupportedOSPlatform("windows")]
public sealed class LinuxSecretStore : ISecretStore
{
    /// <summary>
    /// The permissions of a secret file.
    /// </summary>
    public const UnixFileMode FileMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;

    /// <summary>
    /// The permissions of the secrets folder.
    /// </summary>
    public const UnixFileMode FolderMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

    private readonly IFileSystem _fileSystem;
    private readonly IAppDataPaths _paths;
    private readonly ILogger<LinuxSecretStore> _logger;

    public LinuxSecretStore(IFileSystem fileSystem, IAppDataPaths paths, ILogger<LinuxSecretStore> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(logger);
        _fileSystem = fileSystem;
        _paths = paths;
        _logger = logger;
    }

    /// <inheritdoc />
    public string? Get(string name)
    {
        var file = FilePath(name);
        try
        {
            return _fileSystem.File.Exists(file) ? _fileSystem.File.ReadAllText(file, Encoding.UTF8) : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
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
        var folder = _fileSystem.Path.GetDirectoryName(file)!;
        _fileSystem.Directory.CreateDirectory(folder, FolderMode);
        _fileSystem.File.SetUnixFileMode(folder, FolderMode);
        var temp = file + ".tmp";
        if (_fileSystem.File.Exists(temp))
        {
            _fileSystem.File.Delete(temp);
        }

        var options = new FileStreamOptions
        {
            Mode = System.IO.FileMode.CreateNew,
            Access = FileAccess.Write,
            UnixCreateMode = FileMode,
        };
        using (var stream = _fileSystem.FileStream.New(temp, options))
        {
            stream.Write(Encoding.UTF8.GetBytes(value));
        }

        _fileSystem.File.Move(temp, file, overwrite: true);
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Stored the secret {SecretName}", name);
        }
    }

    /// <inheritdoc />
    public void Delete(string name)
    {
        var file = FilePath(name);
        if (_fileSystem.File.Exists(file))
        {
            _fileSystem.File.Delete(file);
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Deleted the secret {SecretName}", name);
            }
        }
    }

    private string FilePath(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return _fileSystem.Path.Combine(_paths.Root, "secrets", name);
    }
}