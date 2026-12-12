using System.Globalization;

namespace QMM.Core.Storage.Models;

/// <summary>
/// A number of bytes, and the one place that words it for people (in binary units: 1 KB is 1024 bytes).
/// </summary>
/// <param name="Bytes">The number of bytes.</param>
public readonly record struct ByteSize(long Bytes)
{
    /// <summary>
    /// Bytes in a kilobyte.
    /// </summary>
    public const long Kilobyte = 1024;

    /// <summary>
    /// Bytes in a megabyte.
    /// </summary>
    public const long Megabyte = 1024 * Kilobyte;

    /// <summary>
    /// Bytes in a gigabyte.
    /// </summary>
    public const long Gigabyte = 1024 * Megabyte;

    /// <summary>
    /// The exact size, for limits: whole gigabytes or megabytes when it is one ("2 GB"), else bytes with thousands
    /// separators ("1,500 bytes").
    /// </summary>
    public string ToExactText() =>
        Bytes >= Gigabyte && Bytes % Gigabyte == 0
            ? string.Create(CultureInfo.InvariantCulture, $"{Bytes / Gigabyte} GB")
            : Bytes >= Megabyte && Bytes % Megabyte == 0
            ? string.Create(CultureInfo.InvariantCulture, $"{Bytes / Megabyte} MB")
            : string.Create(CultureInfo.InvariantCulture, $"{Bytes:N0} bytes");

    /// <summary>
    /// The size rounded, for progress: kilobytes rounded up under a megabyte ("40 KB"), else megabytes with one decimal
    /// ("1.2 MB").
    /// </summary>
    public string ToApproximateText() => Bytes < Megabyte
        ? string.Create(CultureInfo.InvariantCulture, $"{Kilobytes(Bytes)} KB")
        : string.Create(CultureInfo.InvariantCulture, $"{Megabytes(Bytes)} MB");

    /// <summary>
    /// <paramref name="part" /> of this size, both rounded in this size's unit: "1.2 of 3.0 MB", or "40 of 120 KB" when
    /// this size is under a megabyte.
    /// </summary>
    public string ToApproximateTextOf(ByteSize part) => Bytes < Megabyte
        ? string.Create(CultureInfo.InvariantCulture, $"{Kilobytes(part.Bytes)} of {Kilobytes(Bytes)} KB")
        : string.Create(CultureInfo.InvariantCulture, $"{Megabytes(part.Bytes)} of {Megabytes(Bytes)} MB");

    /// <summary>
    /// Whether <see cref="ToApproximateText" /> words this size and <paramref name="other" /> alike, decided on the
    /// rounded numbers without wording either.
    /// </summary>
    public bool HasSameApproximateText(ByteSize other) => Bytes < Megabyte
        ? other.Bytes < Megabyte && Kilobytes(Bytes) == Kilobytes(other.Bytes)
        : other.Bytes >= Megabyte && MegabyteTenths(Bytes) == MegabyteTenths(other.Bytes);

    private static long Kilobytes(long bytes) => (bytes + Kilobyte - 1) / Kilobyte;

    // Tenths of a megabyte, rounded half away from zero (like the "0.0" format of the quotient).
    private static long MegabyteTenths(long bytes) => ((bytes * 20) + Megabyte) / (2 * Megabyte);

    private static string Megabytes(long bytes)
    {
        var tenths = MegabyteTenths(bytes);
        return string.Create(CultureInfo.InvariantCulture, $"{tenths / 10}.{tenths % 10}");
    }
}