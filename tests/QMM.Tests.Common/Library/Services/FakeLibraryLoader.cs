using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.Tests.Common.Library.Services;

/// <summary>
/// An <see cref="ILibraryLoader" /> that returns <see cref="Snapshot" /> (or throws <see cref="Failure" />) and counts
/// the scans. <see cref="HoldNextLoad" /> keeps the next scan running until the test releases it.
/// </summary>
public sealed class FakeLibraryLoader : ILibraryLoader
{
    private TaskCompletionSource? _hold;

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

    /// <summary>
    /// Makes the next scan wait until the returned source is completed; it returns what <see cref="Snapshot" /> held
    /// when it started (the folder was read before a later change).
    /// </summary>
    public TaskCompletionSource HoldNextLoad()
    {
        _hold = new TaskCompletionSource();
        return _hold;
    }

    /// <inheritdoc />
    public Task<LibrarySnapshot> LoadAsync(CancellationToken cancellationToken = default)
    {
        LoadCount++;
        var result = Failure is null ? Task.FromResult(Snapshot) : Task.FromException<LibrarySnapshot>(Failure);
        if (_hold is { } hold)
        {
            _hold = null;
            return LoadAfterAsync(hold.Task, result);
        }

        return result;
    }

    private static async Task<LibrarySnapshot> LoadAfterAsync(Task hold, Task<LibrarySnapshot> result)
    {
        await hold;
        return await result;
    }
}