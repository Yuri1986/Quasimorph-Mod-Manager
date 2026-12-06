using Avalonia.Media.Imaging;

namespace QMM.App.Library.Abstractions;

/// <summary>
/// Loads a mod's <c>thumbnail.png</c> for the details panel.
/// </summary>
public interface IThumbnailLoader
{
    /// <summary>
    /// Reads and decodes the image at <paramref name="path" /> on a thread-pool thread, scaled down to
    /// <paramref name="width" /> pixels wide. The caller owns (and disposes) the returned image.
    /// </summary>
    /// <returns>The image, or <see langword="null" /> when there is no path or the file can't be read as an image.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<Bitmap?> LoadAsync(string? path, int width, CancellationToken cancellationToken = default);
}