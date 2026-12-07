using QMM.Core.Versioning.Abstractions;
using QMM.Core.Versioning.Models;

namespace QMM.Core.Versioning.Services;

/// <summary>
/// <see cref="ISemanticVersionComparer" /> on <see cref="SemanticVersion" />, which follows the precedence rules of
/// SemVer 2.0 (section 11).
/// </summary>
public sealed class SemanticVersionComparer : ISemanticVersionComparer
{
    /// <inheritdoc />
    public bool TryCompare(string left, string right, out int result)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        result = 0;
        if (!SemanticVersion.TryParse(left, out var a) || !SemanticVersion.TryParse(right, out var b))
        {
            return false;
        }

        result = a.CompareTo(b);
        return true;
    }

    /// <inheritdoc />
    public bool IsPreRelease(string version)
    {
        ArgumentNullException.ThrowIfNull(version);
        return SemanticVersion.TryParse(version, out var parsed) && parsed.IsPreRelease;
    }
}