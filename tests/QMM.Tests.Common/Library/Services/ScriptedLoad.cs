using QMM.Core.Library.Models;

namespace QMM.Tests.Common.Library.Services;

/// <summary>
/// One scan of a <see cref="ScriptedLibraryLoader" />: runs until the test completes or fails it, or its token is
/// cancelled. Continuations run on the completing thread, so the code after the scan has run when the call returns.
/// </summary>
public sealed class ScriptedLoad
{
    private readonly TaskCompletionSource<LibrarySnapshot> _source = new();

    /// <summary>
    /// Starts a scan that ends when <paramref name="cancellationToken" /> is cancelled, unless the test ended it first.
    /// </summary>
    public ScriptedLoad(CancellationToken cancellationToken)
    {
        Token = cancellationToken;
        cancellationToken.Register(() => _source.TrySetCanceled(cancellationToken));
    }

    /// <summary>
    /// The token the scan was started with.
    /// </summary>
    public CancellationToken Token { get; }

    /// <summary>
    /// The scan, as the loader returned it.
    /// </summary>
    public Task<LibrarySnapshot> Task => _source.Task;

    /// <summary>
    /// Whether the scan ended.
    /// </summary>
    public bool IsFinished => _source.Task.IsCompleted;

    /// <summary>
    /// Ends the scan with <paramref name="snapshot" />.
    /// </summary>
    public void Complete(LibrarySnapshot snapshot) => _source.SetResult(snapshot);

    /// <summary>
    /// Ends the scan with <paramref name="exception" />.
    /// </summary>
    public void Fail(Exception exception) => _source.SetException(exception);
}