using System.Globalization;
using System.Text;

using QMM.Core.DesktopIntegration.Abstractions;

namespace QMM.Core.DesktopIntegration.Services;

/// <summary>
/// Writes QMM's freedesktop.org desktop entry (Desktop Entry Specification 1.5): the same file serves as the
/// application-menu entry and the desktop shortcut.
/// </summary>
public sealed class DesktopEntryFormatter : IDesktopEntryFormatter
{
    /// <summary>
    /// The entry's file name, and the icon's name in the icon theme.
    /// </summary>
    public const string Id = "quasimorph-mod-manager";

    /// <summary>
    /// The key that marks an entry QMM wrote.
    /// </summary>
    public const string ManagedKey = "X-QMM-Managed";

    /// <inheritdoc />
    public string Format(string executable, bool hasIcon)
    {
        ArgumentNullException.ThrowIfNull(executable);

        var entry = new StringBuilder();
        entry.Append("[Desktop Entry]\n");
        entry.Append("Type=Application\n");
        entry.Append("Version=1.5\n");
        entry.Append("Name=Quasimorph Mod Manager\n");
        entry.Append("GenericName=Mod manager\n");
        entry.Append("Comment=Install and update Quasimorph mods\n");
        entry.Append(CultureInfo.InvariantCulture, $"Exec={QuoteExec(executable)}\n");
        if (hasIcon)
        {
            entry.Append(CultureInfo.InvariantCulture, $"Icon={Id}\n");
        }

        entry.Append("Terminal=false\n");
        entry.Append("Categories=Game;Utility;\n");
        entry.Append(CultureInfo.InvariantCulture, $"{ManagedKey}=true\n");
        return entry.ToString();
    }

    /// <summary>
    /// Returns the <c>Exec=</c> value in <paramref name="entry" />, or <see langword="null" /> when it has none.
    /// </summary>
    public string? ReadExec(string entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return entry.Split('\n')
            .Select(line => line.TrimEnd('\r'))
            .FirstOrDefault(line => line.StartsWith("Exec=", StringComparison.Ordinal))?["Exec=".Length..];
    }

    /// <summary>
    /// Quotes a path for <c>Exec=</c>: inside double quotes, <c>"</c>, <c>`</c>, <c>$</c> and <c>\</c> get a
    /// backslash, then every backslash is doubled and <c>%</c> becomes <c>%%</c>, because the value is also a string
    /// with escapes and field codes.
    /// </summary>
    public string QuoteExec(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        var quoted = new StringBuilder("\"");
        foreach (var character in path)
        {
            if (character is '"' or '`' or '$' or '\\')
            {
                quoted.Append('\\');
            }

            quoted.Append(character);
        }

        quoted.Append('"');
        return quoted.ToString().Replace("\\", "\\\\", StringComparison.Ordinal).Replace("%", "%%", StringComparison.Ordinal);
    }
}