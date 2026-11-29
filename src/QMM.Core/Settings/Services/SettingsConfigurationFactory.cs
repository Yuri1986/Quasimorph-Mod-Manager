using Microsoft.Extensions.Configuration;

using QMM.Core.Host.Abstractions;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// Builds the settings configuration: defaults and <c>settings.json</c>, then <c>QMM_</c> environment variables
/// (<c>__</c> separates sections), then <c>--Name=value</c> arguments.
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

    public SettingsConfigurationFactory(
        ISettingsFileReader reader,
        ISettingsDefaults defaults,
        ISystemEnvironment environment,
        SettingArguments arguments)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(defaults);
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(arguments);
        _reader = reader;
        _defaults = defaults;
        _environment = environment;
        _arguments = arguments;
    }

    /// <inheritdoc />
    public IConfigurationRoot Create() =>
        new ConfigurationBuilder()
            .Add(new SettingsFileConfigurationSource(_reader, _defaults))
            .AddInMemoryCollection(EnvironmentOverrides())
            .AddInMemoryCollection(ArgumentOverrides())
            .Build();

    private Dictionary<string, string?> EnvironmentOverrides()
    {
        var overrides = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, value) in _environment.GetEnvironmentVariables())
        {
            if (name.Length > EnvironmentPrefix.Length
                && name.StartsWith(EnvironmentPrefix, StringComparison.OrdinalIgnoreCase))
            {
                var key = name[EnvironmentPrefix.Length..].Replace("__", ConfigurationPath.KeyDelimiter, StringComparison.Ordinal);
                overrides[key] = value;
            }
        }

        return overrides;
    }

    private Dictionary<string, string?> ArgumentOverrides()
    {
        var overrides = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var argument in _arguments.Values)
        {
            var separator = argument.IndexOf('=', StringComparison.Ordinal);
            if (argument.StartsWith(ArgumentPrefix, StringComparison.Ordinal) && separator > ArgumentPrefix.Length)
            {
                overrides[argument[ArgumentPrefix.Length..separator]] = argument[(separator + 1)..];
            }
        }

        return overrides;
    }
}