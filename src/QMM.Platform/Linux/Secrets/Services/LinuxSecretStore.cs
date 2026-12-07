using System.IO.Abstractions;
using System.Runtime.Versioning;
using System.Text;

using Microsoft.Extensions.Logging;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Secrets.Abstractions;
using QMM.Platform.Shared.Secrets.Services;

namespace QMM.Platform.Linux.Secrets.Services;

/// <summary>
/// <see cref="ISecretStore" /> on Linux: each secret is a file <c>&lt;AppData&gt;/secrets/&lt;name&gt;</c> that only
/// the user can read and write (<c>0600</c>, in a <c>0700</c> folder). It is written to a temporary file created with
/// those permissions and then moved over the old one, so the value is never readable by others, even briefly.
/// </summary>
[UnsupportedOSPlatform("windows")]
public sealed class LinuxSecretStore : FileSecretStoreBase
{
    /// <summary>
    /// The permissions of a secret file.
    /// </summary>
    public const UnixFileMode FileMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;

    /// <summary>
    /// The permissions of the secrets folder.
    /// </summary>
    public const UnixFileMode FolderMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

    public LinuxSecretStore(IFileSystem fileSystem, IAppDataPaths paths, ILogger<LinuxSecretStore> logger)
        : base(fileSystem, paths, logger)
    {
    }

    /// <inheritdoc />
    protected override string ReadValue(string file) => FileSystem.File.ReadAllText(file, Encoding.UTF8);

    /// <inheritdoc />
    protected override void WriteNewFile(string file, string value)
    {
        var options = new FileStreamOptions
        {
            Mode = System.IO.FileMode.CreateNew,
            Access = FileAccess.Write,
            UnixCreateMode = FileMode,
        };
        using var stream = FileSystem.FileStream.New(file, options);
        stream.Write(Encoding.UTF8.GetBytes(value));
    }

    /// <inheritdoc />
    protected override void CreateFolder(string folder)
    {
        FileSystem.Directory.CreateDirectory(folder, FolderMode);
        FileSystem.File.SetUnixFileMode(folder, FolderMode);
    }
}