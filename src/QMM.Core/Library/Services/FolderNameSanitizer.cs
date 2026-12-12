using System.Globalization;
using System.Text;

using QMM.Core.Library.Abstractions;

namespace QMM.Core.Library.Services;

/// <summary>
/// <see cref="IFolderNameSanitizer" /> with Windows' rules on every OS, so a mods folder can be copied anywhere.
/// </summary>
public sealed class FolderNameSanitizer : IFolderNameSanitizer
{
    private const string InvalidCharacters = "<>:\"/\\|?*";

    // The longest title, in text elements, that TruncateTitle keeps.
    private const int MaxTitleLength = 60;

    private static readonly HashSet<string> DeviceNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    /// <inheritdoc />
    public string Sanitize(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        var builder = new StringBuilder(name.Length);
        foreach (var character in name)
        {
            var replaced = IsInvalid(character) ? ' ' : character;
            if (replaced == ' ' && (builder.Length == 0 || builder[^1] == ' '))
            {
                continue;
            }

            builder.Append(replaced);
        }

        var result = TrimEnd(builder.ToString());
        var dot = result.IndexOf('.', StringComparison.Ordinal);
        var stem = (dot < 0 ? result : result[..dot]).TrimEnd();
        return DeviceNames.Contains(stem) ? result.Insert(stem.Length, "_") : result;
    }

    /// <inheritdoc />
    public string ReplaceInvalidCharacters(string name, char replacement)
    {
        ArgumentNullException.ThrowIfNull(name);

        var builder = new StringBuilder(name.Length);
        foreach (var character in name)
        {
            builder.Append(IsInvalid(character) ? replacement : character);
        }

        return builder.ToString();
    }

    /// <inheritdoc />
    public string TruncateTitle(string title)
    {
        ArgumentNullException.ThrowIfNull(title);

        var elements = new StringInfo(title);
        return elements.LengthInTextElements <= MaxTitleLength
            ? title
            : TrimEnd(elements.SubstringByTextElements(0, MaxTitleLength));
    }

    private static bool IsInvalid(char character) => char.IsControl(character) || InvalidCharacters.Contains(character);

    private static string TrimEnd(string value) => value.TrimEnd('.', ' ');
}