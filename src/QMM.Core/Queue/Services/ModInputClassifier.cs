using QMM.Core.GitHub.Abstractions;
using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Models;
using QMM.Core.Workshop.Abstractions;

namespace QMM.Core.Queue.Services;

/// <summary>
/// <see cref="IModInputClassifier" /> by pattern only; nothing is looked up. A Workshop URL is a
/// <c>steamcommunity.com/sharedfiles/filedetails/?id=&lt;id&gt;</c> or <c>.../workshop/filedetails/?id=&lt;id&gt;</c>
/// address, with or without <c>https://</c> and <c>www.</c>; <see cref="IWorkshopUrls" /> knows the Steam addresses and
/// the ID rule of typed input, and <see cref="IGitHubUrls" /> the GitHub repository addresses.
/// </summary>
public sealed class ModInputClassifier : IModInputClassifier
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

    private readonly IWorkshopUrls _urls;
    private readonly IGitHubUrls _gitHubUrls;

    public ModInputClassifier(IWorkshopUrls urls, IGitHubUrls gitHubUrls)
    {
        ArgumentNullException.ThrowIfNull(urls);
        ArgumentNullException.ThrowIfNull(gitHubUrls);
        _urls = urls;
        _gitHubUrls = gitHubUrls;
    }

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
        // A number is a Workshop ID or nothing; IWorkshopUrls decides which.
        return part.All(char.IsAsciiDigit)
            ? _urls.TryParseItemId(part, out var id)
                ? new ClassifiedInput(part, ModInputKind.Workshop, WorkshopId: id)
                : Reject(part, InvalidIdReason)
            : !TryCreateWebUri(part, out var uri)
            ? Reject(part, UnknownReason)
            : _urls.IsSteamCommunityHost(uri)
            ? ClassifyWorkshopUri(part, uri)
            : _gitHubUrls.IsGitHubHost(uri)
            ? ClassifyGitHubUri(part, uri)
            : Reject(part, UnknownReason);
    }

    private ClassifiedInput ClassifyWorkshopUri(string part, Uri uri) =>
        _urls.TryGetItemId(uri, out var id)
            ? new ClassifiedInput(part, ModInputKind.Workshop, WorkshopId: id)
            : Reject(part, NotWorkshopItemReason);

    private ClassifiedInput ClassifyGitHubUri(string part, Uri uri) =>
        _gitHubUrls.TryGetRepository(uri, out var repository)
            ? new ClassifiedInput(part, ModInputKind.GitHub, GitHub: repository)
            : Reject(part, NotGitHubRepositoryReason);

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
}