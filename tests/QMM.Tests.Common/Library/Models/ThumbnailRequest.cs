using Avalonia.Media.Imaging;

namespace QMM.Tests.Common.Library.Models;

/// <summary>
/// One thumbnail load asked of the <c>ScriptedThumbnailLoader</c>; the test finishes it with <see cref="Complete" />.
/// </summary>
public sealed class ThumbnailRequest
{
    private readonly TaskCompletionSource<Bitmap?> _completion = new();

    public ThumbnailRequest(string? path, int width, CancellationToken cancellationToken)
    {
        Path = path;
        Width = width;
        CancellationToken = cancellationToken;
    }

    /// <summary>
    /// The thumbnail's path.
    /// </summary>
    public string? Path { get; }

    /// <summary>
    /// The width asked for.
    /// </summary>
    public int Width { get; }

    /// <summary>
    /// The caller's cancellation token.
    /// </summary>
    public CancellationToken CancellationToken { get; }

    /// <summary>
    /// What the load returns, once <see cref="Complete" /> was called.
    /// </summary>
    public Task<Bitmap?> Result => _completion.Task;

    /// <summary>
    /// Finishes the load with <paramref name="bitmap" /> (<see langword="null" />: unreadable), even when it was
    /// cancelled, like a decode that was already running.
    /// </summary>
    public void Complete(Bitmap? bitmap) => _completion.SetResult(bitmap);
}