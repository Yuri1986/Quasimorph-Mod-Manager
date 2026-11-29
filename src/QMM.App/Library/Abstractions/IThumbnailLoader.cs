using Avalonia.Media.Imaging;

namespace QMM.App.Library.Abstractions;

/// <summary>
/// Loads a mod's <c>thumbnail.png</c> for the library list.
/// </summary>
public interface IThumbnailLoader
{
    /// <summary>
    /// Loads the image at <paramref name="path" />, scaled down to <paramref name="width" /> pixels wide.
    /// </summary>
    /// <returns>The image, or <see langword="null" /> when there is no path or the file can't be read as an image.</returns>
    Bitmap? Load(string? path, int width);
}