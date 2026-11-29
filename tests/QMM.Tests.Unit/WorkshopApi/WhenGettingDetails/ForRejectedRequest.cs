using QMM.Core.WorkshopApi.Models;

namespace QMM.Tests.Unit.WorkshopApi.WhenGettingDetails;

public class ForRejectedRequest : WorkshopApiTestBase
{
    [Test]
    [Arguments("""{"response":{"result":2}}""")]
    [Arguments("""{"response":null}""")]
    [Arguments("{}")]
    public async Task IsAnInvalidResponseError_AndNotRetried(string json)
    {
        var client = Client(_ => Json(json));

        var result = await client.GetDetailsAsync([1]);

        await Assert.That(result.Error!.Kind).IsEqualTo(WorkshopApiErrorKind.InvalidResponse);
        await Assert.That(Handler.Requests.Count).IsEqualTo(1);
    }
}