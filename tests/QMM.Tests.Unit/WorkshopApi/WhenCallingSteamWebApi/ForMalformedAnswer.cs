using QMM.Core.WorkshopApi.Models;

namespace QMM.Tests.Unit.WorkshopApi.WhenCallingSteamWebApi;

public class ForMalformedAnswer : WorkshopApiTestBase
{
    [Test]
    [Arguments("<html>Error</html>")]
    [Arguments("""{"response":{"result":"ok"}}""")]
    [Arguments("null")]
    [Arguments("""{"response":{"result":2}}""")]
    [Arguments("""{"response":null}""")]
    [Arguments("{}")]
    public async Task IsAnInvalidResponseError_AndNotRetried(string body)
    {
        var client = Client(_ => Json(body));

        var result = await client.GetDetailsAsync([1]);

        await Assert.That(result.Error!.Kind).IsEqualTo(WorkshopApiErrorKind.InvalidResponse);
        await Assert.That(Handler.Requests.Count).IsEqualTo(1);
    }
}