using Microsoft.Extensions.Configuration;

using QMM.Core.Settings.Abstractions;

namespace QMM.Core.Settings.Services;

/// <summary>
/// The configuration source for the first two layers: compiled-in defaults and <c>settings.json</c>.
/// </summary>
public sealed class SettingsFileConfigurationSource : IConfigurationSource
{
    private readonly ISettingsFileReader _reader;
    private readonly ISettingsDefaults _defaults;

    public SettingsFileConfigurationSource(ISettingsFileReader reader, ISettingsDefaults defaults)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(defaults);
        _reader = reader;
        _defaults = defaults;
    }

    /// <inheritdoc />
    public IConfigurationProvider Build(IConfigurationBuilder builder) =>
        new SettingsFileConfigurationProvider(_reader, _defaults);
}