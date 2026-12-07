using System.Globalization;

namespace QMM.Core.Versioning.Models;

/// <summary>
/// A SemVer 2.0 version: major, minor, patch and the pre-release identifiers. Parsing ignores surrounding white space,
/// a leading <c>v</c> (a release tag such as <c>v1.2.3</c>) and <c>+build</c> metadata. Versions order and compare
/// equal by SemVer precedence (section 11), so <c>1.0.0+a</c> equals <c>1.0.0+b</c>.
/// </summary>
public readonly struct SemanticVersion : IComparable<SemanticVersion>, IEquatable<SemanticVersion>
{
    private readonly string[]? _preRelease;

    private SemanticVersion(ulong major, ulong minor, ulong patch, string[] preRelease)
    {
        Major = major;
        Minor = minor;
        Patch = patch;
        _preRelease = preRelease;
    }

    public ulong Major { get; }

    public ulong Minor { get; }

    public ulong Patch { get; }

    /// <summary>
    /// The pre-release identifiers, for example <c>rc</c> and <c>1</c> in <c>1.0.0-rc.1</c>; empty for a release.
    /// </summary>
    public IReadOnlyList<string> PreRelease => _preRelease ?? [];

    /// <summary>
    /// Whether the version has pre-release identifiers.
    /// </summary>
    public bool IsPreRelease => PreRelease.Count > 0;

    public static bool operator ==(SemanticVersion left, SemanticVersion right) => left.Equals(right);

    public static bool operator !=(SemanticVersion left, SemanticVersion right) => !left.Equals(right);

    public static bool operator <(SemanticVersion left, SemanticVersion right) => left.CompareTo(right) < 0;

    public static bool operator <=(SemanticVersion left, SemanticVersion right) => left.CompareTo(right) <= 0;

    public static bool operator >(SemanticVersion left, SemanticVersion right) => left.CompareTo(right) > 0;

    public static bool operator >=(SemanticVersion left, SemanticVersion right) => left.CompareTo(right) >= 0;

    /// <summary>
    /// Parses <paramref name="text" />.
    /// </summary>
    /// <returns><see langword="false" /> when it isn't a SemVer version.</returns>
    public static bool TryParse(string text, out SemanticVersion version)
    {
        ArgumentNullException.ThrowIfNull(text);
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

        version = new SemanticVersion(numbers[0], numbers[1], numbers[2], preRelease);
        return true;
    }

    /// <inheritdoc />
    public int CompareTo(SemanticVersion other)
    {
        var core = Major != other.Major ? Major.CompareTo(other.Major)
            : Minor != other.Minor ? Minor.CompareTo(other.Minor)
            : Patch.CompareTo(other.Patch);
        return core != 0 ? core : ComparePreRelease(PreRelease, other.PreRelease);
    }

    /// <inheritdoc />
    public bool Equals(SemanticVersion other) => CompareTo(other) == 0;

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is SemanticVersion other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Major);
        hash.Add(Minor);
        hash.Add(Patch);
        // Numeric identifiers compare by value (see ComparePreRelease), so rc.1 equals rc.01 and both hash the number.
        foreach (var identifier in PreRelease)
        {
            if (ulong.TryParse(identifier, NumberStyles.None, CultureInfo.InvariantCulture, out var number))
            {
                hash.Add(number);
            }
            else
            {
                hash.Add(identifier, StringComparer.Ordinal);
            }
        }

        return hash.ToHashCode();
    }

    /// <inheritdoc />
    public override string ToString() =>
        string.Create(CultureInfo.InvariantCulture, $"{Major}.{Minor}.{Patch}")
        + (IsPreRelease ? "-" + string.Join('.', PreRelease) : string.Empty);

    // A version without pre-release identifiers is higher than one with them; otherwise identifiers compare one by
    // one (numbers numerically and below text, text by ordinal), and more identifiers win when all shared ones match.
    private static int ComparePreRelease(IReadOnlyList<string> a, IReadOnlyList<string> b)
    {
        if (a.Count == 0 || b.Count == 0)
        {
            return b.Count.CompareTo(a.Count);
        }

        for (var i = 0; i < Math.Min(a.Count, b.Count); i++)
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

        return a.Count.CompareTo(b.Count);
    }
}