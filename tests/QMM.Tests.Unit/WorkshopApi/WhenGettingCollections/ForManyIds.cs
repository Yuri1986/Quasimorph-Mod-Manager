using System.Globalization;
using System.Net;
using System.Text.Json.Nodes;
using System.Web;

using QMM.Core.WorkshopApi.Models;

using TUnit.Assertions.Enums;

namespace QMM.Tests.Unit.WorkshopApi.WhenGettingCollections;

public class ForManyIds : WorkshopApiTestBase
{
    private static readonly ulong[] Ids = [.. Enumerable.Range(1, 150).Select(i => 3_000_000_000UL + (ulong)i)];

    /// <summary>
    /// Answers each request with "not a collection" for every requested ID except <paramref name="collection" />,
    /// which gets two children.
    /// </summary>
    private static async Task<HttpResponseMessage> AnswerAsync(HttpRequestMessage request, ulong collection, CancellationToken cancellationToken)
    {
        var form = HttpUtility.ParseQueryString(await request.Content!.ReadAsStringAsync(cancellationToken));
        var count = int.Parse(form["collectioncount"]!, CultureInfo.InvariantCulture);
        var entries = Enumerable.Range(0, count)
            .Select(i => ulong.Parse(form[$"publishedfileids[{i}]"]!, CultureInfo.InvariantCulture))
            .Select(id => id == collection
                ? new JsonObject
                {
                    ["publishedfileid"] = id.ToString(CultureInfo.InvariantCulture),
                    ["result"] = 1,
                    ["children"] = new JsonArray(
                        new JsonObject { ["publishedfileid"] = "11", ["filetype"] = 0 },
                        new JsonObject { ["publishedfileid"] = "12", ["filetype"] = 0 }),
                }
                : new JsonObject { ["publishedfileid"] = id.ToString(CultureInfo.InvariantCulture), ["result"] = 1 })
            .ToArray();
        return Json(new JsonObject
        {
            ["response"] = new JsonObject
            {
                ["result"] = 1,
                ["resultcount"] = entries.Length,
                ["collectiondetails"] = new JsonArray([.. entries]),
            },
        }.ToJsonString());
    }

    [Test]
    public async Task OneHundredFiftyIds_MakeTwoCalls_AndAreAnsweredInRequestOrder()
    {
        var client = Client((request, cancellationToken) => AnswerAsync(request, Ids[120], cancellationToken));

        var result = await client.GetCollectionsAsync(Ids);

        await Assert.That(Handler.Requests.Count).IsEqualTo(2);
        await Assert.That(Forms.Select(f => f["collectioncount"]!)).IsEquivalentTo(["100", "50"], CollectionOrdering.Matching);
        await Assert.That(Handler.Requests.All(r =>
                r.RequestUri == new Uri("https://steam.test/ISteamRemoteStorage/GetCollectionDetails/v1/")))
            .IsTrue();
        await Assert.That(result.Value!.Select(l => l.Id)).IsEquivalentTo(Ids, CollectionOrdering.Matching);
        await Assert.That(result.Value!.Single(l => l.Status == WorkshopCollectionStatus.Ok).Id).IsEqualTo(Ids[120]);
        await Assert.That(result.Value!.Count(l => l.Status == WorkshopCollectionStatus.NotACollection)).IsEqualTo(149);
    }

    [Test]
    public async Task DuplicateIds_AreRequestedAndReturnedOnce()
    {
        var client = Client((request, cancellationToken) => AnswerAsync(request, 0, cancellationToken));

        var result = await client.GetCollectionsAsync([7, 8, 7]);

        await Assert.That(Forms.Single()["collectioncount"]).IsEqualTo("2");
        await Assert.That(result.Value!.Select(l => l.Id)).IsEquivalentTo([7UL, 8UL], CollectionOrdering.Matching);
    }

    [Test]
    public async Task AnIdMissingFromTheAnswer_IsUnavailable()
    {
        var client = Client(_ => Json("""{"response":{"result":1,"resultcount":0,"collectiondetails":[]}}"""));

        var result = await client.GetCollectionsAsync([7]);

        await Assert.That(result.Value!.Single().Status).IsEqualTo(WorkshopCollectionStatus.Unavailable);
    }

    [Test]
    public async Task ALaterBatchThatFails_FailsTheWholeCall()
    {
        var calls = 0;
        var client = Client((request, cancellationToken) =>
            ++calls == 1
                ? AnswerAsync(request, 0, cancellationToken)
                : Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)));

        var result = await client.GetCollectionsAsync(Ids);

        await Assert.That(result.IsSuccess).IsFalse();
        await Assert.That(result.Error!.Kind).IsEqualTo(WorkshopApiErrorKind.HttpStatus);
    }
}