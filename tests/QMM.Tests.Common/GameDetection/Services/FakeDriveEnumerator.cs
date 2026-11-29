using QMM.Core.GameDetection.Abstractions;

namespace QMM.Tests.Common.GameDetection.Services;

/// <summary>
/// <see cref="IDriveEnumerator" /> that returns the drive roots given by the test.
/// </summary>
public sealed class FakeDriveEnumerator(params string[] roots) : IDriveEnumerator
{
    /// <inheritdoc />
    public IReadOnlyList<string> GetFixedDriveRoots() => roots;
}