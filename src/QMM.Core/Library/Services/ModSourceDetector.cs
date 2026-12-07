using System.Globalization;
using System.Text.RegularExpressions;

using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.Core.Library.Services;

/// <summary>
/// <see cref="IModSourceDetector" />: QMM state first, then a Workshop ID at the start of the folder name.
/// </summary>
public sealed partial class ModSourceDetector : IModSourceDetector
{
    /// <inheritdoc />
    public ulong? GetWorkshopIdFromFolderName(string folder)
    {
        ArgumentNullException.ThrowIfNull(folder);

        var match = WorkshopIdPrefix().Match(folder);
        return match.Success
            && ulong.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var id)
            ? id
            : null;
    }

    /// <inheritdoc />
    public string? GetTitleFromFolderName(string folder)
    {
        ArgumentNullException.ThrowIfNull(folder);

        // The match's own length, not that of the parsed ID: leading zeros ("000123456 Name") stay out of the title.
        var match = WorkshopIdPrefix().Match(folder);
        return match.Success ? folder[match.Length..].Trim() : null;
    }

    /// <inheritdoc />
    public ModSource Detect(string folder, ModStateEntry? state)
    {
        ArgumentNullException.ThrowIfNull(folder);

        return state is not null
            ? state.Source
            : GetWorkshopIdFromFolderName(folder) is { } id ? new WorkshopModSource(id) : new ManualModSource();
    }

    // [0-9] rather than \d, which in .NET also matches non-ASCII digits.
    [GeneratedRegex("^([0-9]{6,12})( |$)", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex WorkshopIdPrefix();
}