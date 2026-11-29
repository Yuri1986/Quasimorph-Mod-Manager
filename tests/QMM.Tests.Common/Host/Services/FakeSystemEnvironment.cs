using QMM.Core.Host.Abstractions;

namespace QMM.Tests.Common.Host.Services;

/// <summary>
/// <see cref="ISystemEnvironment" /> with values set by the test. Anything not set is missing.
/// </summary>
public sealed class FakeSystemEnvironment : ISystemEnvironment
{
    private readonly Dictionary<string, string> _variables = new(StringComparer.Ordinal);
    private readonly Dictionary<Environment.SpecialFolder, string> _folders = [];

    /// <summary>
    /// Sets the environment variable <paramref name="name" />.
    /// </summary>
    public FakeSystemEnvironment WithVariable(string name, string value)
    {
        _variables[name] = value;
        return this;
    }

    /// <summary>
    /// Sets the path of <paramref name="folder" />.
    /// </summary>
    public FakeSystemEnvironment WithFolder(Environment.SpecialFolder folder, string path)
    {
        _folders[folder] = path;
        return this;
    }

    /// <inheritdoc />
    public string? GetEnvironmentVariable(string name) => _variables.GetValueOrDefault(name);

    /// <inheritdoc />
    public string GetFolderPath(Environment.SpecialFolder folder) => _folders.GetValueOrDefault(folder, string.Empty);

    /// <inheritdoc />
    public IReadOnlyDictionary<string, string> GetEnvironmentVariables() =>
        new Dictionary<string, string>(_variables, StringComparer.Ordinal);
}