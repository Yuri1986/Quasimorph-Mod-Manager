using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.Tests.Common.Library.Services;

/// <summary>
/// An <see cref="ILibraryLoader" /> that returns <see cref="Snapshot" /> (or throws <see cref="Failure" />) and counts
/// the scans.
/// </summary>
public sealed class FakeLibraryLoader : ILibraryLoader
{
    /// <summary>
    /// What the next scan returns.
    /// </summary>
    public LibrarySnapshot Snapshot { get; set; } = LibrarySnapshot.Empty;

    /// <summary>
    /// When set, scans throw it.
    /// </summary>
    public Exception? Failure { get; set; }

    /// <summary>
    /// How many scans ran.
    /// </summary>
    public int LoadCount { get; private set; }

    /// <inheritdoc />
    public Task<LibrarySnapshot> LoadAsync(CancellationToken cancellationToken = default)
    {
        LoadCount++;
        return Failure is null ? Task.FromResult(Snapshot) : Task.FromException<LibrarySnapshot>(Failure);
    }
}