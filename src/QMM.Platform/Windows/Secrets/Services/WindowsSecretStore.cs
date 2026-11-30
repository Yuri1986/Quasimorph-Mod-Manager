using System.IO.Abstractions;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;

using Microsoft.Extensions.Logging;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Secrets.Abstractions;

namespace QMM.Platform.Windows.Secrets.Services;

/// <summary>
/// <see cref="ISecretStore" /> on Windows: each secret is encrypted with DPAPI for the current user and kept as
/// <c>&lt;AppData&gt;/secrets/&lt;name&gt;.dpapi</c>, so only the same Windows account can read it.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsSecretStore(IFileSystem fileSystem, IAppDataPaths paths, ILogger<WindowsSecretStore> logger) : ISecretStore
{
    // Ties the encrypted blobs to QMM, so another program using DPAPI for the same user can't mistake them for its own.
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("QMM secret store v1");

    /// <inheritdoc />
    public string? Get(string name)
    {
        var file = FilePath(name);
        try
        {
            if (!fileSystem.File.Exists(file))
            {
                return null;
            }

            var plain = ProtectedData.Unprotect(fileSystem.File.ReadAllBytes(file), Entropy, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(plain);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or CryptographicException)
        {
            logger.LogWarning(exception, "Couldn't read the stored secret {SecretName}", name);
            return null;
        }
    }

    /// <inheritdoc />
    public void Set(string name, string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var file = FilePath(name);
        fileSystem.Directory.CreateDirectory(fileSystem.Path.GetDirectoryName(file)!);
        var temp = file + ".tmp";
        fileSystem.File.WriteAllBytes(temp, ProtectedData.Protect(Encoding.UTF8.GetBytes(value), Entropy, DataProtectionScope.CurrentUser));
        fileSystem.File.Move(temp, file, overwrite: true);
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Stored the secret {SecretName}", name);
        }
    }

    /// <inheritdoc />
    public void Delete(string name)
    {
        var file = FilePath(name);
        if (fileSystem.File.Exists(file))
        {
            fileSystem.File.Delete(file);
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("Deleted the secret {SecretName}", name);
            }
        }
    }

    private string FilePath(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return fileSystem.Path.Combine(paths.Root, "secrets", name + ".dpapi");
    }
}