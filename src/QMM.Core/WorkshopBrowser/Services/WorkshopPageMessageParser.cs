using System.Text.Json;

using QMM.Core.Workshop.Abstractions;
using QMM.Core.WorkshopBrowser.Abstractions;
using QMM.Core.WorkshopBrowser.Models;

namespace QMM.Core.WorkshopBrowser.Services;

/// <summary>
/// <see cref="IWorkshopPageMessageParser" /> with <see cref="JsonDocument" />. A body that is a JSON string holding the
/// object (as some engines deliver a stringified message) is unwrapped once. A message of an unknown type is dropped. IDs follow
/// <see cref="IWorkshopUrls.TryParsePageItemId" /> (6 to 12 digits).
/// </summary>
public sealed class WorkshopPageMessageParser : IWorkshopPageMessageParser
{
    private const int MaxBodyLength = 64 * 1024;
    private const int MaxRequiredItems = 200;

    private readonly IWorkshopUrls _urls;

    public WorkshopPageMessageParser(IWorkshopUrls urls)
    {
        ArgumentNullException.ThrowIfNull(urls);
        _urls = urls;
    }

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

    // The wire names that Assets/workshop.js and the URL script post; any other type is dropped.
    private static WorkshopPageMessageType? TypeOf(string? type) => type switch
    {
        "url" => WorkshopPageMessageType.UrlChanged,
        "add" => WorkshopPageMessageType.Add,
        "remove" => WorkshopPageMessageType.Remove,
        "required" => WorkshopPageMessageType.RequiredItems,
        "notiles" => WorkshopPageMessageType.NoTiles,
        "error" => WorkshopPageMessageType.ScriptError,
        _ => null,
    };

    private WorkshopPageMessage? Read(JsonElement root)
    {
        return TypeOf(String(root, "type")) is not { } type
            ? null
            : new WorkshopPageMessage(
            type,
            ReadId(root.TryGetProperty("id", out var id) ? id : default),
            WebUri(String(root, "url")),
            ReadRequiredItems(root),
            ReadError(root));
    }

    private static string? ReadError(JsonElement root) =>
        String(root, "error") is { } error ? error[..Math.Min(error.Length, WorkshopPageMessage.MaxErrorLength)] : null;

    private ulong? ReadId(JsonElement value)
    {
        var text = value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.GetRawText(),
            _ => null,
        };
        return text is not null && _urls.TryParsePageItemId(text, out var parsed) ? parsed : null;
    }

    // "required": [{id, title}] or ["<id>"]; entries without a valid ID are dropped, and each ID is kept once.
    private List<WorkshopRequiredItem>? ReadRequiredItems(JsonElement root)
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
}