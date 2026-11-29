namespace QMM.Core.Host.Abstractions;

/// <summary>
/// Read access to the process environment, so code that depends on it can be tested with fake values.
/// </summary>
public interface ISystemEnvironment
{
    /// <summary>
    /// Returns the environment variable <paramref name="name" />, or <see langword="null" /> when it isn't set.
    /// </summary>
    string? GetEnvironmentVariable(string name);

    /// <summary>
    /// Returns the path of <paramref name="folder" />, or an empty string when the OS has none.
    /// </summary>
    string GetFolderPath(Environment.SpecialFolder folder);

    /// <summary>
    /// Returns every environment variable of the process.
    /// </summary>
    IReadOnlyDictionary<string, string> GetEnvironmentVariables();
}