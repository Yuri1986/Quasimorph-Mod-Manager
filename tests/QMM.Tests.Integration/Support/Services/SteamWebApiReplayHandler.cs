using System.Globalization;
using System.Net;
using System.Text;
using System.Web;

namespace QMM.Tests.Integration.Support.Services;

/// <summary>
/// Answers Steam Web API POSTs from <c>Fixtures/SteamWebApi/&lt;method&gt;_&lt;ids&gt;.json</c>, chosen by the
/// method in the URL and the posted IDs. Unknown requests get <c>404</c>. Records every request.
/// </summary>
public sealed class SteamWebApiReplayHandler : HttpMessageHandler
{
    private static readonly string FixtureFolder = Path.Combine(AppContext.BaseDirectory, "Fixtures", "SteamWebApi");

    private readonly List<HttpRequestMessage> _requests = [];

    /// <summary>
    /// Every request received so far, in order.
    /// </summary>
    public IReadOnlyList<HttpRequestMessage> Requests => _requests;

    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        _requests.Add(request);
        var method = request.RequestUri!.Segments[^2].TrimEnd('/');
        var form = HttpUtility.ParseQueryString(await request.Content!.ReadAsStringAsync(cancellationToken));
        var count = int.Parse(form["itemcount"] ?? form["collectioncount"]!, CultureInfo.InvariantCulture);
        var ids = Enumerable.Range(0, count).Select(i => form[$"publishedfileids[{i}]"]);
        var path = Path.Combine(FixtureFolder, $"{method}_{string.Join('_', ids)}.json");

        if (request.Method != HttpMethod.Post || !File.Exists(path))
        {
            return new HttpResponseMessage(HttpStatusCode.NotFound) { RequestMessage = request };
        }

        var json = await File.ReadAllTextAsync(path, cancellationToken);
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
            RequestMessage = request,
        };
    }
}