using Microsoft.Extensions.Configuration;

using QMM.Core.Host.Abstractions;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// Builds the settings configuration: defaults and <c>settings.json</c>, then <c>QMM_</c> environment variables
/// (<c>__</c> separates sections), then <c>--Name=value</c> arguments. An override whose value doesn't convert to its
/// setting's type is left out, so the layer below applies, and reported through <see cref="IRejectedSettingOverrides" />.
/// </summary>
public sealed class SettingsConfigurationFactory : ISettingsConfigurationFactory
{
    /// <summary>
    /// The prefix of environment variables that override settings.
    /// </summary>
    public const string EnvironmentPrefix = "QMM_";

    private const string ArgumentPrefix = "--";

    private readonly ISettingsFileReader _reader;
    private readonly ISettingsDefaults _defaults;
    private readonly ISystemEnvironment _environment;
    private readonly SettingArguments _arguments;
    private readonly IRejectedSettingOverrides _rejected;

    public SettingsConfigurationFactory(
        ISettingsFileReader reader,
        ISettingsDefaults defaults,
        ISystemEnvironment environment,
        SettingArguments arguments,
        IRejectedSettingOverrides rejected)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(defaults);
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(rejected);
        _reader = reader;
        _defaults = defaults;
        _environment = environment;
        _arguments = arguments;
        _rejected = rejected;
    }

    /// <inheritdoc />
    public IConfigurationRoot Create()
    {
        var problems = new List<string>();
        var configuration = new ConfigurationBuilder()
            .Add(new SettingsFileConfigurationSource(_reader, _defaults))
            .AddInMemoryCollection(EnvironmentOverrides(problems))
            .AddInMemoryCollection(ArgumentOverrides(problems))
            .Build();
        _rejected.Report(problems);
        return configuration;
    }

    // Binding the override alone uses the same conversion as binding the whole configuration later, which would throw
    // for every reader of the settings.
    private static bool Converts(string key, string? value)
    {
        var single = new ConfigurationBuilder()
            .AddInMemoryCollection([new KeyValuePair<string, string?>(key, value)])
            .Build();
        try
        {
            single.Bind(new QmmSettings());
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    private static void Add(Dictionary<string, string?> overrides, string key, string? value, string origin, List<string> problems)
    {
        if (Converts(key, value))
        {
            overrides[key] = value;
        }
        else
        {
            problems.Add($"Ignored {origin}: \"{value}\" isn't a valid value for {key}.");
        }
    }

    private Dictionary<string, string?> EnvironmentOverrides(List<string> problems)
    {
        var overrides = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, value) in _environment.GetEnvironmentVariables())
        {
            if (name.Length > EnvironmentPrefix.Length
                && name.StartsWith(EnvironmentPrefix, StringComparison.OrdinalIgnoreCase))
            {
                var key = name[EnvironmentPrefix.Length..].Replace("__", ConfigurationPath.KeyDelimiter, StringComparison.Ordinal);
                Add(overrides, key, value, $"the environment variable {name}", problems);
            }
        }

        return overrides;
    }

    private Dictionary<string, string?> ArgumentOverrides(List<string> problems)
    {
        var overrides = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var argument in _arguments.Values)
        {
            var separator = argument.IndexOf('=', StringComparison.Ordinal);
            if (argument.StartsWith(ArgumentPrefix, StringComparison.Ordinal) && separator > ArgumentPrefix.Length)
            {
                Add(
                    overrides,
                    argument[ArgumentPrefix.Length..separator],
                    argument[(separator + 1)..],
                    $"the argument {argument[..separator]}",
                    problems);
            }
        }

        return overrides;
    }
}