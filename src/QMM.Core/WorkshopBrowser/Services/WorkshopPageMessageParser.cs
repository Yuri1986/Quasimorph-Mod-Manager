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
public sealed partial class WorkshopPageMessageParser : IWorkshopPageMessageParser
{
    private const int MaxBodyLength = 64 * 1024;
    private const int MaxRequiredItems = 200;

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

    private static WorkshopPageMessage? Read(JsonElement root)
    {
        var type = String(root, "type");
        return string.IsNullOrEmpty(type)
            ? null
            : new WorkshopPageMessage(
            type,
            ReadId(root.TryGetProperty("id", out var id) ? id : default),
            String(root, "title"),
            WebUri(String(root, "url")),
            ReadRequiredItems(root));
    }

    private static ulong? ReadId(JsonElement value)
    {
        var text = value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.GetRawText(),
            _ => null,
        };
        return text is not null
            && Id().IsMatch(text)
            && ulong.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;
    }

    // "required": [{id, title}] or ["<id>"]; entries without a valid ID are dropped, and each ID is kept once.
    private static List<WorkshopRequiredItem>? ReadRequiredItems(JsonElement root)
    {
        if (!root.TryGetProperty("required", out var list) || list.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var items = new List<WorkshopRequiredItem>();
        foreach (var entry in list.EnumerateArray().Take(MaxRequiredItems))
        {
            var isObject = entry.ValueKind == JsonValueKind.Object;
            var id = ReadId(isObject ? (entry.TryGetProperty("id", out var value) ? value : default) : entry);
            if (id is { } valid && items.TrueForAll(item => item.Id != valid))
            {
                items.Add(new WorkshopRequiredItem(valid, (isObject ? String(entry, "title") : null) ?? string.Empty));
            }
        }

        return items;
    }

    [GeneratedRegex("^[0-9]{6,12}$", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex Id();
}