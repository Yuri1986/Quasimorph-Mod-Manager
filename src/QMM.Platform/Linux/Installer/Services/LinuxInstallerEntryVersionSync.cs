using QMM.Core.Installer.Abstractions;

namespace QMM.Platform.Linux.Installer.Services;

/// <summary>
/// <see cref="IInstallerEntryVersionSync" /> on Linux, where the AppImage and the tar.gz leave no entry in a list of
/// installed apps, so there is nothing to keep in step.
/// </summary>
public sealed class LinuxInstallerEntryVersionSync : IInstallerEntryVersionSync
{
    /// <inheritdoc />
    public void Sync()
    {
    }
}