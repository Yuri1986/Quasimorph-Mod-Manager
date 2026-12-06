using Avalonia.Media.Imaging;

using QMM.App.Library.Abstractions;
using QMM.Tests.Common.Library.Models;

namespace QMM.Tests.Common.Library.Services;

/// <summary>
/// <see cref="IThumbnailLoader" /> that records each load and leaves it running until the test completes its
/// <see cref="ThumbnailRequest" />.
/// </summary>
public sealed class ScriptedThumbnailLoader : IThumbnailLoader
{
    private readonly List<ThumbnailRequest> _requests = [];

    /// <summary>
    /// The loads asked for, in order.
    /// </summary>
    public IReadOnlyList<ThumbnailRequest> Requests => _requests;

    /// <inheritdoc />
    public Task<Bitmap?> LoadAsync(string? path, int width, CancellationToken cancellationToken = default)
    {
        var request = new ThumbnailRequest(path, width, cancellationToken);
        _requests.Add(request);
        return request.Result;
    }
}