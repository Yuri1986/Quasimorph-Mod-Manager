using System.IO.Abstractions;

using Avalonia.Media.Imaging;

using Microsoft.Extensions.Logging;

using QMM.App.Library.Abstractions;

namespace QMM.App.Library.Services;

/// <summary>
/// <see cref="IThumbnailLoader" /> that decodes the file through <see cref="IFileSystem" />. A broken image is logged
/// and shown as no thumbnail.
/// </summary>
public sealed class ThumbnailLoader(IFileSystem fileSystem, ILogger<ThumbnailLoader> logger) : IThumbnailLoader
{
    /// <inheritdoc />
    public Bitmap? Load(string? path, int width)
    {
        if (string.IsNullOrEmpty(path) || !fileSystem.File.Exists(path))
        {
            return null;
        }

        try
        {
            using var stream = fileSystem.File.OpenRead(path);
            return Bitmap.DecodeToWidth(stream, width);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or NotSupportedException)
        {
            logger.LogWarning(exception, "Couldn't read the thumbnail {ThumbnailPath}", path);
            return null;
        }
    }
}