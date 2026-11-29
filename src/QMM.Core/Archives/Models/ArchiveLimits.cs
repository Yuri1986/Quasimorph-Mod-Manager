using System.Globalization;

namespace QMM.Core.Archives.Models;

/// <summary>
/// The caps on what one extraction (or folder copy) may write.
/// </summary>
/// <param name="MaxTotalBytes">The most bytes all files together may hold, counted while writing.</param>
/// <param name="MaxEntries">The most entries (files and folders) the archive may have.</param>
public sealed record ArchiveLimits(long MaxTotalBytes, int MaxEntries)
{
    /// <summary>
    /// The spec's caps: 2 GB and 50,000 entries.
    /// </summary>
    public static readonly ArchiveLimits Default = new(2L * Gigabyte, 50_000);

    private const long Megabyte = 1024 * 1024;
    private const long Gigabyte = 1024 * Megabyte;

    /// <summary>
    /// <see cref="MaxTotalBytes" /> for messages: whole gigabytes or megabytes when it is one ("2 GB"), else bytes.
    /// </summary>
    public string MaxTotalSizeText =>
        MaxTotalBytes >= Gigabyte && MaxTotalBytes % Gigabyte == 0
            ? string.Create(CultureInfo.InvariantCulture, $"{MaxTotalBytes / Gigabyte} GB")
            : MaxTotalBytes >= Megabyte && MaxTotalBytes % Megabyte == 0
            ? string.Create(CultureInfo.InvariantCulture, $"{MaxTotalBytes / Megabyte} MB")
            : string.Create(CultureInfo.InvariantCulture, $"{MaxTotalBytes:N0} bytes");

    /// <summary>
    /// <see cref="MaxEntries" /> for messages, with thousands separators ("50,000").
    /// </summary>
    public string MaxEntriesText => MaxEntries.ToString("N0", CultureInfo.InvariantCulture);
}