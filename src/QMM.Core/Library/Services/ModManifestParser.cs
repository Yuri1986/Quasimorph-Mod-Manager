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
            new ModManifest(
                document.UniqueModName.Trim(),
                Clean(document.Assemblies),
                Clean(document.Dependencies),
                Text(document.Author),
                WebAddress(Text(document.AuthorUrl))),
            null);
    }

    private static ManifestReadResult Invalid(string error) => new(ManifestStatus.Invalid, null, error);

    private static string[] Clean(List<string?>? values) =>
        values is null ? [] : [.. values.Where(value => !string.IsNullOrWhiteSpace(value)).Select(value => value!.Trim())];

    private static string? Text(JsonElement? value) =>
        value is { ValueKind: JsonValueKind.String } element && element.GetString() is { } text && !string.IsNullOrWhiteSpace(text)
            ? text.Trim()
            : null;

    // A manifest comes from any archive or folder, so only a web address is kept: never a file:// or custom scheme that
    // "open the author's page" would hand to the OS.
    private static Uri? WebAddress(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
            ? uri
            : null;

    private sealed class ManifestDocument
    {
        public string? UniqueModName { get; set; }

        public List<string?>? Assemblies { get; set; }

        public List<string?>? Dependencies { get; set; }

        // Read as JSON elements: a number or an object in these optional fields must not make the manifest invalid.
        public JsonElement? Author { get; set; }

        public JsonElement? AuthorUrl { get; set; }
    }
}