using QMM.App.Startup.Models;

namespace QMM.App.Startup.Abstractions;

/// <summary>
/// Turns command-line arguments into <see cref="StartupOptions" />.
/// </summary>
public interface IStartupOptionsParser
{
    /// <summary>
    /// Parses <paramref name="args" /> into <see cref="StartupOptions" />.
    /// </summary>
    StartupOptions Parse(IReadOnlyList<string> args);
}