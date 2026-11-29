using QMM.Core.WorkshopApi.Models;

namespace QMM.Tests.Unit.WorkshopApi.WhenCallingSteamWebApi;

public class ForNetworkError : WorkshopApiTestBase
{
    [Test]
    public async Task IsRetriedOnce_ThenReportedAsNetwork()
    {
        var client = Client(HttpResponseMessage (_) => throw new HttpRequestException("No such host is known."));

        var result = await client.GetDetailsAsync([1]);

        await Assert.That(result.Error!.Kind).IsEqualTo(WorkshopApiErrorKind.Network);
        await Assert.That(result.Error.Message).Contains("No such host is known.");
        await Assert.That(Handler.Requests.Count).IsEqualTo(2);
    }
}