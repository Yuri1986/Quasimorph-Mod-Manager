using System.Runtime.InteropServices;

using Avalonia;
using Avalonia.Media.Imaging;

namespace QMM.Tests.UI.Support.Services;

/// <summary>
/// Compares a rendered frame with a golden image for the current OS (<c>&lt;name&gt;.&lt;os&gt;.png</c> next to the
/// test). A missing golden or a mismatch saves the frame to <c>TestResults/golden-candidates</c> in the repository
/// (uploaded by CI), so a new golden can be reviewed and committed.
/// </summary>
public sealed class GoldenScreenshot
{
    // A pixel differs when a channel differs by more than this (anti-aliasing noise stays below it).
    private const int ChannelTolerance = 24;

    // The share of differing pixels allowed before the frame counts as changed.
    private const double PixelTolerance = 0.002;

    public GoldenScreenshot(string folder, string name, string? os = null)
    {
        FileName = $"{name}.{os ?? CurrentOs()}.png";
        GoldenPath = Path.Combine(AppContext.BaseDirectory, folder, FileName);
    }

    /// <summary>
    /// The golden's file name for this OS.
    /// </summary>
    public string FileName { get; }

    /// <summary>
    /// The golden's full path in the test output.
    /// </summary>
    public string GoldenPath { get; }

    /// <summary>
    /// The OS names used in golden file names.
    /// </summary>
    public static IReadOnlyList<string> OsNames { get; } = ["linux", "windows"];

    /// <summary>
    /// Whether a golden exists for this OS.
    /// </summary>
    public bool Exists => File.Exists(GoldenPath);

    /// <summary>
    /// Compares <paramref name="frame" /> with the golden.
    /// </summary>
    /// <returns><see langword="null" /> when they match, otherwise why not.</returns>
    public string? Compare(Bitmap frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        using var golden = new Bitmap(GoldenPath);
        if (golden.PixelSize != frame.PixelSize)
        {
            return $"size {frame.PixelSize} differs from the golden's {golden.PixelSize}";
        }

        var expected = ReadPixels(golden);
        var actual = ReadPixels(frame);
        var differing = 0;
        for (var i = 0; i < expected.Length; i += 4)
        {
            for (var channel = 0; channel < 4; channel++)
            {
                if (Math.Abs(expected[i + channel] - actual[i + channel]) > ChannelTolerance)
                {
                    differing++;
                    break;
                }
            }
        }

        var share = differing / (expected.Length / 4.0);
        return share <= PixelTolerance ? null : $"{differing} pixels ({share:P2}) differ from the golden";
    }

    /// <summary>
    /// Saves <paramref name="frame" /> as a candidate golden and returns its path.
    /// </summary>
    public string SaveCandidate(Bitmap frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        var candidates = Path.Combine(FindResultsRoot(), "TestResults", "golden-candidates");
        Directory.CreateDirectory(candidates);
        var path = Path.Combine(candidates, FileName);
        frame.Save(path, new PngBitmapEncoderOptions());
        return path;
    }

    private static string CurrentOs() =>
        OperatingSystem.IsWindows() ? "windows" : "linux";

    // The repository root (where CI collects TestResults), or the test output when run elsewhere.
    private static string FindResultsRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "QMM.slnx")))
            {
                return dir.FullName;
            }
        }

        return AppContext.BaseDirectory;
    }

    // Both bitmaps go through the same PNG decoder, so they share one pixel format and compare byte by byte.
    /// <summary>
    /// The pixels of <paramref name="bitmap" /> as BGRA bytes, row by row.
    /// </summary>
    public static byte[] ReadPixels(Bitmap bitmap)
    {
        using var png = new MemoryStream();
        bitmap.Save(png, new PngBitmapEncoderOptions());
        png.Position = 0;
        using var decoded = new Bitmap(png);

        var size = decoded.PixelSize;
        var stride = size.Width * 4;
        var bytes = new byte[stride * size.Height];
        var handle = GCHandle.Alloc(bytes, GCHandleType.Pinned);
        try
        {
            decoded.CopyPixels(new PixelRect(size), handle.AddrOfPinnedObject(), bytes.Length, stride);
        }
        finally
        {
            handle.Free();
        }

        return bytes;
    }
}