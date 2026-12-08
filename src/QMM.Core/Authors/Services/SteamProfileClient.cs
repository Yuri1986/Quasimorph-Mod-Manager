using System.Net.Http.Headers;

using Microsoft.Extensions.Logging;

using QMM.Core.Authors.Abstractions;
using QMM.Core.Authors.Models;
using QMM.Core.Http.Abstractions;
using QMM.Core.Http.Exceptions;
using QMM.Core.Workshop.Abstractions;

namespace QMM.Core.Authors.Services;

/// <summary>
/// <see cref="ISteamProfileClient" /> on <see cref="IHttpRequestTimeout" />: a GET of the profile's XML summary, parsed
/// by <see cref="ISteamProfileParser" />. Steam calls this summary deprecated but still serves it; when it stops, the
/// details panel shows the profile link without a name.
/// </summary>
public sealed class SteamProfileClient : ISteamProfileClient
{
    private readonly IHttpRequestTimeout _requests;
    private readonly ISteamProfileParser _parser;
    private readonly IWorkshopAddresses _addresses;
    private readonly ModAuthorOptions _options;
    private readonly ILogger<SteamProfileClient> _logger;

    public SteamProfileClient(
        IHttpRequestTimeout requests,
        ISteamProfileParser parser,
        IWorkshopAddresses addresses,
        ModAuthorOptions options,
        ILogger<SteamProfileClient> logger)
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
    public async Task<string?> GetPersonaNameAsync(ulong steamId, CancellationToken cancellationToken = default)
    {
        var uri = _addresses.ProfileXml(steamId);
        try
        {
            return await _requests.RunAsync(
                _options.ProfileTimeout,
                (client, token) => ReadAsync(client, uri, token),
                cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestTimedOutException)
        {
            _logger.LogWarning("Steam profile {SteamId}: Steam didn't answer in time", steamId);
            return null;
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning(exception, "Steam profile {SteamId}: couldn't reach Steam", steamId);
            return null;
        }
    }

    private async Task<string?> ReadAsync(HttpClient client, Uri uri, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/xml"));
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseContentRead, cancellationToken)
            .ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Steam profile {Uri}: Steam answered HTTP {StatusCode}", uri, (int)response.StatusCode);
            return null;
        }

        var xml = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        return _parser.PersonaName(xml);
    }
}