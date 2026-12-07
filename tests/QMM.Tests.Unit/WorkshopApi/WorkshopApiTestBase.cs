using System.Collections.Specialized;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using System.Web;

using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.Http.Services;
using QMM.Core.WorkshopApi.Models;
using QMM.Core.WorkshopApi.Services;
using QMM.Tests.Common.Http.Services;

namespace QMM.Tests.Unit.WorkshopApi;

/// <summary>
/// The real client and transport over a <see cref="StubHttpMessageHandler" />, with no retry delay. The request timeout
/// is generous so a busy CI runner can't turn an answered request into a timeout; timeout tests shorten it through
/// <see cref="RequestTimeout" />.
/// </summary>
public abstract class WorkshopApiTestBase
{
    protected const uint AppId = WorkshopApiOptions.QuasimorphAppId;

    /// <summary>
    /// The timeout of one request.
    /// </summary>
    protected virtual TimeSpan RequestTimeout => TimeSpan.FromSeconds(30);

    /// <summary>
    /// The options' most IDs per call.
    /// </summary>
    protected virtual int MaxBatchSize => 100;

    protected StubHttpMessageHandler Handler { get; private set; } = new();

    protected StubHttpClientFactory Factory { get; private set; } = new(new StubHttpMessageHandler());

    /// <summary>
    /// The form fields of every request, in order.
    /// </summary>
    protected IReadOnlyList<NameValueCollection> Forms =>
        [.. Handler.Bodies.Select(body => HttpUtility.ParseQueryString(body ?? string.Empty))];

    protected WorkshopApiClient Client(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond)
    {
        Handler = new StubHttpMessageHandler(respond);
        Factory = new StubHttpClientFactory(Handler);
        var options = new WorkshopApiOptions
        {
            BaseAddress = new Uri("https://steam.test/"),
            Timeout = RequestTimeout,
            RetryDelay = TimeSpan.Zero,
            MaxBatchSize = MaxBatchSize,
        };
        var transport = new SteamWebApiTransport(new HttpRequestTimeout(Factory, TimeProvider.System), options, TimeProvider.System, NullLogger<SteamWebApiTransport>.Instance);
        return new WorkshopApiClient(transport, options, NullLogger<WorkshopApiClient>.Instance);
    }

    protected WorkshopApiClient Client(Func<HttpRequestMessage, HttpResponseMessage> respond) =>
        Client((request, _) => Task.FromResult(respond(request)));

    /// <summary>
    /// Answers each details request with a Quasimorph item for every requested ID.
    /// </summary>
    protected WorkshopApiClient ClientAnsweringOkForEveryId() =>
        Client((request, cancellationToken) => AnswerOkForEveryIdAsync(request, cancellationToken));

    protected static async Task<HttpResponseMessage> AnswerOkForEveryIdAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var form = HttpUtility.ParseQueryString(await request.Content!.ReadAsStringAsync(cancellationToken));
        var count = int.Parse(form["itemcount"]!, CultureInfo.InvariantCulture);
        var entries = Enumerable.Range(0, count)
            .Select(i => Item(ulong.Parse(form[$"publishedfileids[{i}]"]!, CultureInfo.InvariantCulture)))
            .ToArray();
        return Json(Details(entries));
    }

    protected static JsonObject Item(ulong id, uint appId = AppId, int result = 1) =>
        new()
        {
            ["publishedfileid"] = id.ToString(CultureInfo.InvariantCulture),
            ["result"] = result,
            ["title"] = $"Mod {id}",
            ["time_updated"] = 1_700_000_000,
            ["file_size"] = "12345",
            ["consumer_app_id"] = appId,
            ["preview_url"] = $"https://images.test/{id}.png",
        };

    protected static string Details(params JsonObject[] entries) =>
        new JsonObject
        {
            ["response"] = new JsonObject
            {
                ["result"] = 1,
                ["resultcount"] = entries.Length,
                ["publishedfiledetails"] = new JsonArray([.. entries]),
            },
        }.ToJsonString();

    protected static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
}