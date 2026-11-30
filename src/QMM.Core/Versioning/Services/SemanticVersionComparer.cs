using System.Globalization;

using QMM.Core.Versioning.Abstractions;

namespace QMM.Core.Versioning.Services;

/// <summary>
/// <see cref="ISemanticVersionComparer" /> following the precedence rules of SemVer 2.0 (section 11).
/// </summary>
public sealed class SemanticVersionComparer : ISemanticVersionComparer
{
    /// <inheritdoc />
    public bool TryCompare(string left, string right, out int result)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        result = 0;
        if (!TryParse(left, out var a) || !TryParse(right, out var b))
        {
            return false;
        }

        for (var i = 0; i < a.Core.Length; i++)
        {
            var core = a.Core[i].CompareTo(b.Core[i]);
            if (core != 0)
            {
                result = core;
                return true;
            }
        }

        result = ComparePreRelease(a.PreRelease, b.PreRelease);
        return true;
    }

    /// <inheritdoc />
    public bool IsPreRelease(string version)
    {
        ArgumentNullException.ThrowIfNull(version);
        return TryParse(version, out var parsed) && parsed.PreRelease.Length > 0;
    }

    // A version without pre-release identifiers is higher than one with them; otherwise identifiers compare one by
    // one (numbers numerically and below text, text by ordinal), and more identifiers win when all shared ones match.
    private static int ComparePreRelease(string[] a, string[] b)
    {
        if (a.Length == 0 || b.Length == 0)
        {
            return b.Length.CompareTo(a.Length);
        }

        for (var i = 0; i < Math.Min(a.Length, b.Length); i++)
        {
            var aNumeric = ulong.TryParse(a[i], NumberStyles.None, CultureInfo.InvariantCulture, out var aNumber);
            var bNumeric = ulong.TryParse(b[i], NumberStyles.None, CultureInfo.InvariantCulture, out var bNumber);
            var compared = (aNumeric, bNumeric) switch
            {
                (true, true) => aNumber.CompareTo(bNumber),
                (true, false) => -1,
                (false, true) => 1,
                _ => string.CompareOrdinal(a[i], b[i]),
            };
            if (compared != 0)
            {
                return Math.Sign(compared);
            }
        }

        return a.Length.CompareTo(b.Length);
    }

    private static bool TryParse(string text, out Parsed version)
    {
        version = default;
        var value = text.Trim();
        if (value.StartsWith('v') || value.StartsWith('V'))
        {
            value = value[1..];
        }

        var plus = value.IndexOf('+', StringComparison.Ordinal);
        if (plus >= 0)
        {
            value = value[..plus];
        }

        var dash = value.IndexOf('-', StringComparison.Ordinal);
        var core = dash >= 0 ? value[..dash] : value;
        var preRelease = dash >= 0 ? value[(dash + 1)..].Split('.') : [];
        if (preRelease.Any(identifier => identifier.Length == 0 || !identifier.All(c => char.IsAsciiLetterOrDigit(c) || c == '-')))
        {
            return false;
        }

        var parts = core.Split('.');
        if (parts.Length != 3)
        {
            return false;
        }

        var numbers = new ulong[3];
        for (var i = 0; i < 3; i++)
        {
            if (parts[i].Length == 0 || !ulong.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out numbers[i]))
            {
                return false;
            }
        }

        version = new Parsed(numbers, preRelease);
        return true;
    }

    /// <summary>
    /// A parsed version: major, minor, patch and the pre-release identifiers.
    /// </summary>
    private readonly record struct Parsed(ulong[] Core, string[] PreRelease);
}