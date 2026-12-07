using System.Globalization;
using System.Text.RegularExpressions;

using QMM.Core.Workshop.Abstractions;

namespace QMM.Core.Workshop.Services;

/// <summary>
/// <see cref="IWorkshopUrls" /> by pattern only; nothing is looked up.
/// </summary>
public sealed partial class WorkshopUrls : IWorkshopUrls
{
    private const string SteamCommunityHost = "steamcommunity.com";

    private const string WwwSteamCommunityHost = "www.steamcommunity.com";

    private static readonly string[] DetailPaths = ["sharedfiles/filedetails", "workshop/filedetails"];

    /// <inheritdoc />
    public bool IsSteamCommunityHost(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        return uri.IsAbsoluteUri
            && (string.Equals(uri.Host, SteamCommunityHost, StringComparison.OrdinalIgnoreCase)
                || string.Equals(uri.Host, WwwSteamCommunityHost, StringComparison.OrdinalIgnoreCase));
    }

    /// <inheritdoc />
    public bool IsDetailPath(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        return DetailPaths.Contains(uri.AbsolutePath.Trim('/'), StringComparer.OrdinalIgnoreCase);
    }

    /// <inheritdoc />
    public bool TryGetItemId(Uri uri, out ulong id)
    {
        ArgumentNullException.ThrowIfNull(uri);
        id = 0;
        if (!IsSteamCommunityHost(uri) || !IsDetailPath(uri))
        {
            return false;
        }

        var value = uri.Query.TrimStart('?')
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(pair => pair.Split('=', 2))
            .Where(pair => pair.Length == 2 && string.Equals(pair[0], "id", StringComparison.OrdinalIgnoreCase))
            .Select(pair => pair[1])
            .FirstOrDefault();
        return value is not null && TryParseItemId(value, out id);
    }

    /// <inheritdoc />
    public bool TryGetPageItemId(Uri uri, out ulong id)
    {
        ArgumentNullException.ThrowIfNull(uri);
        id = 0;
        var value = uri.Query.TrimStart('?')
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(pair => pair.Split('=', 2))
            .Where(parts => string.Equals(Uri.UnescapeDataString(parts[0]), "id", StringComparison.OrdinalIgnoreCase))
            .Select(parts => parts.Length == 2 ? Uri.UnescapeDataString(parts[1]) : string.Empty)
            .FirstOrDefault();
        return value is not null && TryParsePageItemId(value, out id);
    }

    /// <inheritdoc />
    public bool TryParseItemId(string text, out ulong id)
    {
        ArgumentNullException.ThrowIfNull(text);
        id = 0;
        return Digits().IsMatch(text)
            && ulong.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out id)
            && id > 0;
    }

    /// <inheritdoc />
    public bool TryParsePageItemId(string text, out ulong id)
    {
        ArgumentNullException.ThrowIfNull(text);
        id = 0;
        return PageId().IsMatch(text) && ulong.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out id);
    }

    /// <inheritdoc />
    public Uri DetailPage(ulong id) =>
        new(string.Create(CultureInfo.InvariantCulture, $"https://steamcommunity.com/sharedfiles/filedetails/?id={id}"));

    /// <inheritdoc />
    public Uri ChangeNotesPage(ulong id) =>
        new(string.Create(CultureInfo.InvariantCulture, $"https://steamcommunity.com/sharedfiles/filedetails/changelog/{id}"));

    [GeneratedRegex("^[0-9]+$", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex Digits();

    [GeneratedRegex("^[0-9]{6,12}$", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex PageId();
}