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
    public Task<Bitmap?> LoadAsync(string? path, int width, CancellationToken cancellationToken = default) =>
        string.IsNullOrEmpty(path)
            ? Task.FromResult<Bitmap?>(null)
            : Task.Run(() => Decode(path, width, cancellationToken), cancellationToken);

    // Runs on a thread-pool thread: reading and decoding a large image would stall the UI.
    private Bitmap? Decode(string path, int width, CancellationToken cancellationToken)
    {
        if (!_fileSystem.File.Exists(path))
        {
            return null;
        }

        try
        {
            using var stream = _fileSystem.File.OpenRead(path);
            cancellationToken.ThrowIfCancellationRequested();
            return Bitmap.DecodeToWidth(stream, width);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or NotSupportedException)
        {
            _logger.LogWarning(exception, "Couldn't read the thumbnail {ThumbnailPath}", path);
            return null;
        }
    }
}