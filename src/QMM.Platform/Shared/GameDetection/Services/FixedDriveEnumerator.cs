using System.IO.Abstractions;

using QMM.Core.GameDetection.Abstractions;

namespace QMM.Platform.Shared.GameDetection.Services;

/// <summary>
/// <see cref="IDriveEnumerator" /> over <see cref="IFileSystem.DriveInfo" />: the ready drives of type
/// <see cref="DriveType.Fixed" />.
/// </summary>
public sealed class FixedDriveEnumerator(IFileSystem fileSystem) : IDriveEnumerator
{
    /// <inheritdoc />
    public IReadOnlyList<string> GetFixedDriveRoots() =>
        [.. fileSystem.DriveInfo.GetDrives()
            .Where(drive => drive.DriveType == DriveType.Fixed && drive.IsReady)
            .Select(drive => drive.RootDirectory.FullName)];
}