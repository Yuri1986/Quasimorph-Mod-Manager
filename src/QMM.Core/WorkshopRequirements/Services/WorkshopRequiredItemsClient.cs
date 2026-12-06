using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;

using Microsoft.Extensions.Logging;

using QMM.Core.Http.Models;
using QMM.Core.WorkshopRequirements.Abstractions;
using QMM.Core.WorkshopRequirements.Models;

namespace QMM.Core.WorkshopRequirements.Services;

/// <summary>
/// <see cref="IWorkshopRequiredItemsClient" /> on <see cref="IHttpClientFactory" />: a GET of the detail page in
/// English with a browser User-Agent, parsed by <see cref="IWorkshopRequiredItemsPageParser" />. Approach from SoftKnight
/// Workshop Manager's <c>RequirementsService</c> (Apache-2.0); no code copied, and a rate-limit page counts as unknown.
/// </summary>
public sealed class WorkshopRequiredItemsClient : IWorkshopRequiredItemsClient
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IWorkshopRequiredItemsPageParser _parser;
    private readonly WorkshopRequirementsOptions _options;
    private readonly ILogger<WorkshopRequiredItemsClient> _logger;

    public WorkshopRequiredItemsClient(
        IHttpClientFactory httpClientFactory,
        IWorkshopRequiredItemsPageParser parser,
        WorkshopRequirementsOptions options,
        ILogger<WorkshopRequiredItemsClient> logger)
    {
        ArgumentNullException.ThrowIfNull(httpClientFactory);
        ArgumentNullException.ThrowIfNull(parser);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);
        _httpClientFactory = httpClientFactory;
        _parser = parser;
        _options = options;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<WorkshopRequiredItemsLookup> GetAsync(ulong id, CancellationToken cancellationToken = default)
    {
        var uri = new Uri(string.Format(CultureInfo.InvariantCulture, _options.DetailPageFormat, id));
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_options.Timeout);
        try
        {
            using var client = _httpClientFactory.CreateClient(HttpClientNames.Default);
            client.Timeout = Timeout.InfiniteTimeSpan;
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            request.Headers.UserAgent.ParseAdd(_options.BrowserUserAgent);
            request.Headers.AcceptLanguage.Add(new StringWithQualityHeaderValue("en-US"));
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/html"));
            // Steam picks the page language from this cookie before Accept-Language; the parser relies on English only
            // for the rate-limit text.
            request.Headers.Add("Cookie", "Steam_Language=english");

            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseContentRead, timeout.Token)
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

            var html = await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false);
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
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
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
}