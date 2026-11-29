namespace QMM.Core.GameLaunch.Abstractions;

/// <summary>
/// Splits the <b>Launch command</b> setting into a program and its arguments.
/// </summary>
public interface ILaunchCommandParser
{
    /// <summary>
    /// Splits <paramref name="command" /> at spaces; double quotes group a part that contains spaces and are removed.
    /// Backslashes are kept as they are, so Windows paths need no escaping.
    /// </summary>
    /// <returns>The program followed by its arguments.</returns>
    /// <exception cref="FormatException">The command is empty or has an unclosed quote.</exception>
    IReadOnlyList<string> Split(string command);
}