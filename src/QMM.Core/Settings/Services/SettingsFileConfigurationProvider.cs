using System.Text.Json;
using System.Text.Json.Nodes;

using Microsoft.Extensions.Configuration;

using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// Provides the defaults overlaid with <c>settings.json</c>, merged property by property before flattening. A list
/// in the file therefore replaces the default list as a whole (configuration would otherwise merge lists index by
/// index), and an empty list stays empty. Unknown keys of the file are not provided.
/// </summary>
public sealed class SettingsFileConfigurationProvider : ConfigurationProvider
{
    private readonly ISettingsFileReader _reader;
    private readonly ISettingsDefaults _defaults;

    public SettingsFileConfigurationProvider(ISettingsFileReader reader, ISettingsDefaults defaults)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(defaults);
        _reader = reader;
        _defaults = defaults;
    }

    /// <inheritdoc />
    public override void Load()
    {
        var merged = ToJson(_defaults.Create());
        foreach (var (name, value) in ToJson(_reader.Read().Content))
        {
            if (value is not null)
            {
                merged[name] = value.DeepClone();
            }
        }

        var data = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, value) in merged)
        {
            Flatten(data, name, value);
        }

        Data = data;
    }

    private static JsonObject ToJson(SettingsFile settings) =>
        JsonSerializer.SerializeToNode(settings with { AdditionalProperties = null }, JsonSerializerOptions.Web)
            as JsonObject ?? [];

    private static void Flatten(Dictionary<string, string?> data, string key, JsonNode? node)
    {
        switch (node)
        {
            case JsonObject properties:
                foreach (var (name, value) in properties)
                {
                    Flatten(data, ConfigurationPath.Combine(key, name), value);
                }

                break;
            case JsonArray items:
                for (var i = 0; i < items.Count; i++)
                {
                    Flatten(data, ConfigurationPath.Combine(key, i.ToString(System.Globalization.CultureInfo.InvariantCulture)), items[i]);
                }

                break;
            case JsonValue value:
                data[key] = value.GetValueKind() == JsonValueKind.String ? value.GetValue<string>() : value.ToJsonString();
                break;
        }
    }
}