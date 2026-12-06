using System.Text.Json;

using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.Core.Library.Services;

/// <summary>
/// <see cref="IModManifestParser" /> on <c>System.Text.Json</c>.
/// </summary>
public sealed class ModManifestParser : IModManifestParser
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    /// <inheritdoc />
    public ManifestReadResult Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        ManifestDocument? document;
        try
        {
            document = JsonSerializer.Deserialize<ManifestDocument>(json, Options);
        }
        catch (JsonException exception)
        {
            return Invalid($"modmanifest.json isn't valid: {exception.Message}");
        }

        return document is null
            ? Invalid("modmanifest.json is null, not a JSON object.")
            : string.IsNullOrWhiteSpace(document.UniqueModName)
            ? Invalid("modmanifest.json has no UniqueModName.")
            : new ManifestReadResult(
            ManifestStatus.Valid,
            new ModManifest(document.UniqueModName.Trim(), Clean(document.Assemblies), Clean(document.Dependencies)),
            null);
    }

    private static ManifestReadResult Invalid(string error) => new(ManifestStatus.Invalid, null, error);

    private static string[] Clean(List<string?>? values) =>
        values is null ? [] : [.. values.Where(value => !string.IsNullOrWhiteSpace(value)).Select(value => value!.Trim())];

    private sealed class ManifestDocument
    {
        public string? UniqueModName { get; set; }

        public List<string?>? Assemblies { get; set; }

        public List<string?>? Dependencies { get; set; }
    }
}