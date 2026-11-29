using System.Text;

using QMM.Core.GameLaunch.Abstractions;

namespace QMM.Core.GameLaunch.Services;

/// <summary>
/// <see cref="ILaunchCommandParser" /> with the simple rules users expect from a shortcut's target: spaces separate,
/// double quotes group.
/// </summary>
public sealed class LaunchCommandParser : ILaunchCommandParser
{
    /// <inheritdoc />
    public IReadOnlyList<string> Split(string command)
    {
        ArgumentNullException.ThrowIfNull(command);

        var parts = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;
        var hasPart = false;
        foreach (var character in command)
        {
            if (character == '"')
            {
                inQuotes = !inQuotes;
                hasPart = true;
            }
            else if (char.IsWhiteSpace(character) && !inQuotes)
            {
                if (hasPart)
                {
                    parts.Add(current.ToString());
                    current.Clear();
                    hasPart = false;
                }
            }
            else
            {
                current.Append(character);
                hasPart = true;
            }
        }

        if (inQuotes)
        {
            throw new FormatException("The launch command has a quote that isn't closed.");
        }

        if (hasPart)
        {
            parts.Add(current.ToString());
        }

        return parts.Count == 0 || parts[0].Length == 0
            ? throw new FormatException("The launch command names no program.")
            : parts;
    }
}