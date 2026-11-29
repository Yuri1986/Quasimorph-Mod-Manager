using QMM.Core.Host.Abstractions;

namespace QMM.Platform.Shared.Host.Services;

/// <summary>
/// <see cref="ISystemEnvironment" /> backed by <see cref="Environment" />.
/// </summary>
public sealed class SystemEnvironment : ISystemEnvironment
{
    /// <inheritdoc />
    public string? GetEnvironmentVariable(string name) => Environment.GetEnvironmentVariable(name);

    /// <inheritdoc />
    public string GetFolderPath(Environment.SpecialFolder folder) =>
        Environment.GetFolderPath(folder, Environment.SpecialFolderOption.DoNotVerify);

    /// <inheritdoc />
    public IReadOnlyDictionary<string, string> GetEnvironmentVariables()
    {
        var variables = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (System.Collections.DictionaryEntry entry in Environment.GetEnvironmentVariables())
        {
            if (entry.Key is string name && entry.Value is string value)
            {
                variables[name] = value;
            }
        }

        return variables;
    }
}