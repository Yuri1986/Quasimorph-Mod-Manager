using System.Runtime.Versioning;
using System.Security.Principal;
using System.Text;

namespace QMM.Tests.E2E.Support.Services;

/// <summary>
/// Looks into the current user's Recycle Bin on a drive: every deleted item has a <c>$I…</c> file in
/// <c>&lt;drive&gt;\$Recycle.Bin\&lt;user SID&gt;</c> that records its original path (format 2 since Windows 10: an
/// 8-byte version, the size, the deletion time, the path length in characters, then the UTF-16 path; format 1 has a
/// fixed 260-character path instead of the length).
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class RecycleBinReader
{
    private const int Version1PathOffset = 24;
    private const int Version2LengthOffset = 24;
    private const int Version2PathOffset = 28;

    private readonly string? _sid = WindowsIdentity.GetCurrent().User?.Value;

    /// <summary>
    /// Whether the Recycle Bin of <paramref name="originalPath" />'s drive holds an item that was there.
    /// </summary>
    public bool Holds(string originalPath)
    {
        ArgumentNullException.ThrowIfNull(originalPath);

        var root = Path.GetPathRoot(Path.GetFullPath(originalPath));
        if (_sid is null || root is null)
        {
            return false;
        }

        var bin = Path.Combine(root, "$Recycle.Bin", _sid);
        if (!Directory.Exists(bin))
        {
            return false;
        }

        var wanted = Path.TrimEndingDirectorySeparator(Path.GetFullPath(originalPath));
        return Directory.EnumerateFiles(bin, "$I*").Any(file =>
            string.Equals(OriginalPathOf(file), wanted, StringComparison.OrdinalIgnoreCase));
    }

    private static string? OriginalPathOf(string infoFile)
    {
        try
        {
            var bytes = File.ReadAllBytes(infoFile);
            if (bytes.Length < Version2PathOffset)
            {
                return null;
            }

            var text = BitConverter.ToInt64(bytes, 0) switch
            {
                1 => Encoding.Unicode.GetString(bytes, Version1PathOffset, bytes.Length - Version1PathOffset),
                2 => Encoding.Unicode.GetString(
                    bytes,
                    Version2PathOffset,
                    Math.Min(BitConverter.ToInt32(bytes, Version2LengthOffset) * 2, bytes.Length - Version2PathOffset)),
                _ => null,
            };
            return text is null ? null : Path.TrimEndingDirectorySeparator(text.TrimEnd('\0'));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}