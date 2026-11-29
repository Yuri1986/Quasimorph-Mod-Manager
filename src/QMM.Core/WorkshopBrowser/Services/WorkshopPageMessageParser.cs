using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

using QMM.Core.WorkshopBrowser.Abstractions;
using QMM.Core.WorkshopBrowser.Models;

namespace QMM.Core.WorkshopBrowser.Services;

/// <summary>
/// <see cref="IWorkshopPageMessageParser" /> with <see cref="JsonDocument" />. A body that is a JSON string holding the
/// object (as some engines deliver a stringified message) is unwrapped once.
/// </summary>
public sealed class WorkshopPageMessageParser : IWorkshopPageMessageParser
{
    private const int MaxBodyLength = 64 * 1024;

    private readonly Regex _id = new("^[0-9]{6,12}$", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    /// <inheritdoc />
    public WorkshopPageMessage? Parse(string? body)
    {
        if (string.IsNullOrWhiteSpace(body) || body.Length > MaxBodyLength)
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            if (root.ValueKind == JsonValueKind.String)
            {
                var inner = root.GetString();
                return inner is not null && inner.TrimStart().StartsWith('{') ? Parse(inner) : null;
            }

            return root.ValueKind == JsonValueKind.Object ? Read(root) : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? String(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static Uri? WebUri(string? text) =>
        Uri.TryCreate(text, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
            ? uri
            : null;

    private WorkshopPageMessage? Read(JsonElement root)
    {
        var type = String(root, "type");
        if (string.IsNullOrEmpty(type))
        {
            return null;
        }

        var idText = root.TryGetProperty("id", out var idValue)
            ? idValue.ValueKind switch
            {
                JsonValueKind.String => idValue.GetString(),
                JsonValueKind.Number => idValue.GetRawText(),
                _ => null,
            }
            : null;
        ulong? id = idText is not null
            && _id.IsMatch(idText)
            && ulong.TryParse(idText, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;
        return new WorkshopPageMessage(type, id, String(root, "title"), WebUri(String(root, "url")));
    }
}