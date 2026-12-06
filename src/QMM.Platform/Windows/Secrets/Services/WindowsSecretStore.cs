using System.IO.Abstractions;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;

using Microsoft.Extensions.Logging;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Secrets.Abstractions;
using QMM.Platform.Shared.Secrets.Services;

namespace QMM.Platform.Windows.Secrets.Services;

/// <summary>
/// <see cref="ISecretStore" /> on Windows: each secret is encrypted with DPAPI for the current user and kept as
/// <c>&lt;AppData&gt;/secrets/&lt;name&gt;.dpapi</c>, so only the same Windows account can read it.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsSecretStore : FileSecretStoreBase
{
    // Ties the encrypted blobs to QMM, so another program using DPAPI for the same user can't mistake them for its own.
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("QMM secret store v1");

    public WindowsSecretStore(IFileSystem fileSystem, IAppDataPaths paths, ILogger<WindowsSecretStore> logger)
        : base(fileSystem, paths, logger)
    {
    }

    /// <inheritdoc />
    protected override string FileExtension => ".dpapi";

    /// <inheritdoc />
    protected override string ReadValue(string file)
    {
        var plain = ProtectedData.Unprotect(FileSystem.File.ReadAllBytes(file), Entropy, DataProtectionScope.CurrentUser);
        return Encoding.UTF8.GetString(plain);
    }

    /// <inheritdoc />
    protected override void WriteNewFile(string file, string value) =>
        FileSystem.File.WriteAllBytes(file, ProtectedData.Protect(Encoding.UTF8.GetBytes(value), Entropy, DataProtectionScope.CurrentUser));

    /// <inheritdoc />
    protected override bool IsReadFailure(Exception exception) =>
        base.IsReadFailure(exception) || exception is CryptographicException;
}