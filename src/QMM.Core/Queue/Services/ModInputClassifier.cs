using System.Globalization;
using System.Text.RegularExpressions;

using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Models;

namespace QMM.Core.Queue.Services;

/// <summary>
/// <see cref="IModInputClassifier" /> by pattern only; nothing is looked up. A Workshop URL is a
/// <c>steamcommunity.com/sharedfiles/filedetails/?id=&lt;id&gt;</c> or <c>.../workshop/filedetails/?id=&lt;id&gt;</c>
/// address, with or without <c>https://</c> and <c>www.</c>.
/// </summary>
public sealed partial class ModInputClassifier : IModInputClassifier
{
    /// <summary>
    /// The reason given for text that matches no pattern.
    /// </summary>
    public const string UnknownReason = "isn't a Workshop ID, a Workshop item URL or a GitHub repository URL";

    /// <summary>
    /// The reason given for a number that can't be a Workshop ID.
    /// </summary>
    public const string InvalidIdReason = "isn't a valid Workshop ID";

    /// <summary>
    /// The reason given for a Steam address that isn't a Workshop item page.
    /// </summary>
    public const string NotWorkshopItemReason = "isn't a Workshop item page (…/filedetails/?id=<ID>)";

    /// <summary>
    /// The reason given for a GitHub address that isn't a repository, its releases or one release.
    /// </summary>
    public const string NotGitHubRepositoryReason =
        "isn't a GitHub repository, releases page or release (github.com/<owner>/<repo>)";

    private static readonly char[] Separators = ['\r', '\n', ','];

    private static readonly string[] WorkshopPaths = ["sharedfiles/filedetails", "workshop/filedetails"];

    /// <inheritdoc />
    public IReadOnlyList<ClassifiedInput> Classify(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return [.. text
            .Split(Separators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(ClassifyPart)];
    }

    private ClassifiedInput ClassifyPart(string part)
    {
        if (Digits().IsMatch(part))
        {
            return ParseId(part) is { } id
                ? new ClassifiedInput(part, ModInputKind.Workshop, WorkshopId: id)
                : Reject(part, InvalidIdReason);
        }

        if (!TryCreateWebUri(part, out var uri))
        {
            return Reject(part, UnknownReason);
        }

        var host = uri.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? uri.Host[4..] : uri.Host;
        return string.Equals(host, "steamcommunity.com", StringComparison.OrdinalIgnoreCase)
            ? ClassifyWorkshopUri(part, uri)
            : string.Equals(host, "github.com", StringComparison.OrdinalIgnoreCase)
            ? ClassifyGitHubUri(part, uri)
            : Reject(part, UnknownReason);
    }

    private static ClassifiedInput ClassifyWorkshopUri(string part, Uri uri)
    {
        var path = uri.AbsolutePath.Trim('/');
        if (!WorkshopPaths.Contains(path, StringComparer.OrdinalIgnoreCase))
        {
            return Reject(part, NotWorkshopItemReason);
        }

        var id = uri.Query.TrimStart('?')
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(pair => pair.Split('=', 2))
            .Where(pair => pair.Length == 2 && string.Equals(pair[0], "id", StringComparison.OrdinalIgnoreCase))
            .Select(pair => Digits().IsMatch(pair[1]) ? ParseId(pair[1]) : null)
            .FirstOrDefault();
        return id is { } workshopId
            ? new ClassifiedInput(part, ModInputKind.Workshop, WorkshopId: workshopId)
            : Reject(part, NotWorkshopItemReason);
    }

    private static ClassifiedInput ClassifyGitHubUri(string part, Uri uri)
    {
        var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Select(Uri.UnescapeDataString)
            .ToArray();
        if (segments.Length < 2)
        {
            return Reject(part, NotGitHubRepositoryReason);
        }

        var owner = segments[0];
        var repository = segments[1].EndsWith(".git", StringComparison.OrdinalIgnoreCase) ? segments[1][..^4] : segments[1];
        if (!Owner().IsMatch(owner) || !Repository().IsMatch(repository) || repository is "." or "..")
        {
            return Reject(part, NotGitHubRepositoryReason);
        }

        string? tag = null;
        var rest = segments[2..];
        if (rest.Length == 0
            || (rest.Length == 1 && string.Equals(rest[0], "releases", StringComparison.OrdinalIgnoreCase)))
        {
            tag = null;
        }
        else if (rest.Length >= 3
            && string.Equals(rest[0], "releases", StringComparison.OrdinalIgnoreCase)
            && string.Equals(rest[1], "tag", StringComparison.OrdinalIgnoreCase))
        {
            // A tag may itself contain slashes (for example "release/1.2").
            tag = string.Join('/', rest[2..]);
        }
        else
        {
            return Reject(part, NotGitHubRepositoryReason);
        }

        return new ClassifiedInput(
            part,
            ModInputKind.GitHub,
            GitHub: new GitHubRepositoryReference(owner, repository, tag));
    }

    private static ulong? ParseId(string digits) =>
        ulong.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0 ? id : null;

    private static bool TryCreateWebUri(string part, out Uri uri)
    {
        var text = part.Contains("://", StringComparison.Ordinal) ? part : "https://" + part;
        if (Uri.TryCreate(text, UriKind.Absolute, out var parsed)
            && (parsed.Scheme == Uri.UriSchemeHttps || parsed.Scheme == Uri.UriSchemeHttp)
            && parsed.Host.Contains('.', StringComparison.Ordinal))
        {
            uri = parsed;
            return true;
        }

        uri = null!;
        return false;
    }

    private static ClassifiedInput Reject(string part, string reason) => new(part, ModInputKind.Rejected, Reason: reason);

    [GeneratedRegex("^[0-9]+$", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex Digits();

    [GeneratedRegex("^[A-Za-z0-9](?:[A-Za-z0-9-]{0,38})$", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex Owner();

    [GeneratedRegex("^[A-Za-z0-9._-]{1,100}$", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex Repository();
}