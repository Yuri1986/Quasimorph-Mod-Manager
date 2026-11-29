using Microsoft.Extensions.Configuration;

namespace QMM.Core.Settings.Abstractions;

/// <summary>
/// Builds the layered settings configuration.
/// </summary>
public interface ISettingsConfigurationFactory
{
    /// <summary>
    /// Returns a configuration with the layers defaults, <c>settings.json</c>, <c>QMM_</c> environment variables and
    /// <c>--Name=value</c> arguments, later layers winning.
    /// </summary>
    IConfigurationRoot Create();
}