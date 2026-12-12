using Avalonia;
using Avalonia.Media.Imaging;

namespace QMM.Tests.UI.Support.Services;

/// <summary>
/// A blank preview image of a given size for the thumbnail tests. Use it on the headless UI thread (Skia renders it).
/// </summary>
public sealed class SampleThumbnail
{
    private readonly PixelSize _size;

    public SampleThumbnail(int width = 64, int height = 64)
    {
        _size = new PixelSize(width, height);
    }

    /// <summary>
    /// A new bitmap of the image; the caller owns it.
    /// </summary>
    public Bitmap CreateBitmap() => new RenderTargetBitmap(_size);

    /// <summary>
    /// The image as the bytes of a PNG file.
    /// </summary>
    public byte[] PngBytes()
    {
        using var bitmap = CreateBitmap();
        using var stream = new MemoryStream();
        bitmap.Save(stream, new PngBitmapEncoderOptions());
        return stream.ToArray();
    }
}