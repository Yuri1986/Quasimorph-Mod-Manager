using System.IO.Abstractions;

using Avalonia.Media.Imaging;

using Microsoft.Extensions.Logging;

using QMM.App.Library.Abstractions;

namespace QMM.App.Library.Services;

/// <summary>
/// <see cref="IThumbnailLoader" /> that decodes the file through <see cref="IFileSystem" />. A broken image is logged
/// and shown as no thumbnail.
/// </summary>
public sealed class ThumbnailLoader : IThumbnailLoader
{
    private readonly IFileSystem _fileSystem;
    private readonly ILogger<ThumbnailLoader> _logger;

    public ThumbnailLoader(IFileSystem fileSystem, ILogger<ThumbnailLoader> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(logger);
        _fileSystem = fileSystem;
        _logger = logger;
    }

    /// <inheritdoc />
    public Bitmap? Load(string? path, int width)
    {
        if (string.IsNullOrEmpty(path) || !_fileSystem.File.Exists(path))
        {
            return null;
        }

        try
        {
            using var stream = _fileSystem.File.OpenRead(path);
            return Bitmap.DecodeToWidth(stream, width);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or NotSupportedException)
        {
            _logger.LogWarning(exception, "Couldn't read the thumbnail {ThumbnailPath}", path);
            return null;
        }
    }
}