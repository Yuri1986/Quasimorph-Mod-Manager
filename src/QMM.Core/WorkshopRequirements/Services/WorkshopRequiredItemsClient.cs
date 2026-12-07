using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;

using Microsoft.Extensions.Logging;

using QMM.Core.Http.Abstractions;
using QMM.Core.Http.Exceptions;
using QMM.Core.Workshop.Abstractions;
using QMM.Core.WorkshopRequirements.Abstractions;
using QMM.Core.WorkshopRequirements.Models;

namespace QMM.Core.WorkshopRequirements.Services;

/// <summary>
/// <see cref="IWorkshopRequiredItemsClient" /> on <see cref="IHttpRequestTimeout" />: a GET of the detail page in
/// English with a browser User-Agent, parsed by <see cref="IWorkshopRequiredItemsPageParser" />. Approach from SoftKnight
/// Workshop Manager's <c>RequirementsService</c> (Apache-2.0); no code copied, and a rate-limit page counts as unknown.
/// </summary>
public sealed class WorkshopRequiredItemsClient : IWorkshopRequiredItemsClient
{
    private readonly IHttpRequestTimeout _requests;
    private readonly IWorkshopRequiredItemsPageParser _parser;
    private readonly IWorkshopAddresses _addresses;
    private readonly WorkshopRequirementsOptions _options;
    private readonly ILogger<WorkshopRequiredItemsClient> _logger;

    public WorkshopRequiredItemsClient(
        IHttpRequestTimeout requests,
        IWorkshopRequiredItemsPageParser parser,
        IWorkshopAddresses addresses,
        WorkshopRequirementsOptions options,
        ILogger<WorkshopRequiredItemsClient> logger)
    {
        ArgumentNullException.ThrowIfNull(requests);
        ArgumentNullException.ThrowIfNull(parser);
        ArgumentNullException.ThrowIfNull(addresses);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);
        _requests = requests;
        _parser = parser;
        _addresses = addresses;
        _options = options;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<WorkshopRequiredItemsLookup> GetAsync(ulong id, CancellationToken cancellationToken = default)
    {
        var uri = _addresses.DetailPage(id);
        try
        {
            return await _requests.RunAsync(
                _options.Timeout,
                (client, token) => ReadAsync(client, id, uri, token),
                cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestTimedOutException)
        {
            return WorkshopRequiredItemsLookup.Unknown(id, "Steam didn't answer in time.");
        }
        catch (HttpRequestException exception)
        {
            return WorkshopRequiredItemsLookup.Unknown(id, $"Couldn't reach Steam: {exception.Message}");
        }
        catch (RegexMatchTimeoutException exception)
        {
            _logger.LogWarning(exception, "Workshop item {WorkshopId}: reading its required items took too long", id);
            return WorkshopRequiredItemsLookup.Unknown(id, "Steam's page took too long to read.");
        }
    }

    private async Task<WorkshopRequiredItemsLookup> ReadAsync(
        HttpClient client,
        ulong id,
        Uri uri,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.UserAgent.ParseAdd(_options.BrowserUserAgent);
        request.Headers.AcceptLanguage.Add(new StringWithQualityHeaderValue("en-US"));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/html"));
        // Steam picks the page language from this cookie before Accept-Language; the parser relies on English only
        // for the rate-limit text.
        request.Headers.Add("Cookie", "Steam_Language=english");

        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseContentRead, cancellationToken)
            .ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            return WorkshopRequiredItemsLookup.RateLimited(id);
        }

        if (!response.IsSuccessStatusCode)
        {
            return WorkshopRequiredItemsLookup.Unknown(
                id,
                string.Create(CultureInfo.InvariantCulture, $"Steam answered HTTP {(int)response.StatusCode}."));
        }

        var html = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        var lookup = _parser.Parse(id, html);
        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug(
                "Workshop item {WorkshopId}: required items {Status}, {Count} found",
                id,
                lookup.Status,
                lookup.Items.Count);
        }

        return lookup;
    }
}