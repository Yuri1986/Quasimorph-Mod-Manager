using QMM.Core.GameDetection.Abstractions;

namespace QMM.Tests.Common.GameDetection.Services;

/// <summary>
/// <see cref="IDriveEnumerator" /> that returns the drive roots given by the test.
/// </summary>
public sealed class FakeDriveEnumerator : IDriveEnumerator
{
    private readonly string[] _roots;

    public FakeDriveEnumerator(params string[] roots)
    {
        _roots = roots;
    }

    /// <inheritdoc />
    public IReadOnlyList<string> GetFixedDriveRoots() => _roots;
}