using System.Net;

using QMM.Core.Http.Models;
using QMM.Core.WorkshopApi.Models;

using TUnit.Assertions.Enums;

namespace QMM.Tests.Unit.WorkshopApi.WhenGettingDetails;

public class ForManyIds : WorkshopApiTestBase
{
    private static readonly ulong[] Ids = [.. Enumerable.Range(1, 250).Select(i => 3_000_000_000UL + (ulong)i)];

    [Test]
    public async Task TwoHundredFiftyIds_MakeThreeCallsOfAtMostOneHundred()
    {
        var result = await ClientAnsweringOkForEveryId().GetDetailsAsync(Ids);

        await Assert.That(result.IsSuccess).IsTrue();
        await Assert.That(Handler.Requests.Count).IsEqualTo(3);
        await Assert.That(Forms.Select(f => f["itemcount"]!)).IsEquivalentTo(["100", "100", "50"], CollectionOrdering.Matching);
        await Assert.That(Handler.Requests.All(r => r.Method == HttpMethod.Post)).IsTrue();
        await Assert.That(Handler.Requests.All(r =>
                r.RequestUri == new Uri("https://steam.test/ISteamRemoteStorage/GetPublishedFileDetails/v1/")))
            .IsTrue();
        await Assert.That(Handler.Requests.All(r =>
                r.Content!.Headers.ContentType!.MediaType == "application/x-www-form-urlencoded"))
            .IsTrue();
        await Assert.That(Factory.CreatedNames).IsEquivalentTo([HttpClientNames.Default, HttpClientNames.Default, HttpClientNames.Default], CollectionOrdering.Matching);
    }

    [Test]
    public async Task EveryIdIsSentOnce_WithIndexedFieldNames_AndAnsweredInRequestOrder()
    {
        var result = await ClientAnsweringOkForEveryId().GetDetailsAsync(Ids);

        var sent = Forms.SelectMany(f =>
            Enumerable.Range(0, int.Parse(f["itemcount"]!, System.Globalization.CultureInfo.InvariantCulture))
                .Select(i => ulong.Parse(f[$"publishedfileids[{i}]"]!, System.Globalization.CultureInfo.InvariantCulture)));
        await Assert.That(sent).IsEquivalentTo(Ids, CollectionOrdering.Matching);
        await Assert.That(result.Value!.Select(l => l.Id)).IsEquivalentTo(Ids, CollectionOrdering.Matching);
        await Assert.That(result.Value!.All(l => l.Status == WorkshopItemStatus.Ok)).IsTrue();
    }

    [Test]
    public async Task DuplicateIds_AreRequestedAndReturnedOnce()
    {
        var result = await ClientAnsweringOkForEveryId().GetDetailsAsync([7, 8, 7, 9, 8]);

        await Assert.That(Forms.Single()["itemcount"]).IsEqualTo("3");
        await Assert.That(result.Value!.Select(l => l.Id)).IsEquivalentTo([7UL, 8UL, 9UL], CollectionOrdering.Matching);
    }

    [Test]
    public async Task NoIds_MakeNoCall()
    {
        var result = await ClientAnsweringOkForEveryId().GetDetailsAsync([]);

        await Assert.That(result.Value!).IsEmpty();
        await Assert.That(Handler.Requests).IsEmpty();
    }

    [Test]
    public async Task ALaterBatchThatFails_FailsTheWholeCall()
    {
        var calls = 0;
        var client = Client((request, cancellationToken) =>
            ++calls == 1
                ? AnswerOkForEveryIdAsync(request, cancellationToken)
                : Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)));

        var result = await client.GetDetailsAsync(Ids);

        await Assert.That(result.IsSuccess).IsFalse();
        await Assert.That(result.Error!.Kind).IsEqualTo(WorkshopApiErrorKind.HttpStatus);
        await Assert.That(Handler.Requests.Count).IsEqualTo(2);
    }
}