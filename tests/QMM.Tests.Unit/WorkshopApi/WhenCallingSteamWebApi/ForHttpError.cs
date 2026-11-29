using System.Net;

using QMM.Core.WorkshopApi.Models;

namespace QMM.Tests.Unit.WorkshopApi.WhenCallingSteamWebApi;

public class ForHttpError : WorkshopApiTestBase
{
    [Test]
    [Arguments(HttpStatusCode.ServiceUnavailable)]
    [Arguments(HttpStatusCode.InternalServerError)]
    [Arguments(HttpStatusCode.TooManyRequests)]
    public async Task ATransientStatus_IsRetriedOnce_ThenReported(HttpStatusCode status)
    {
        var client = Client(_ => new HttpResponseMessage(status));

        var result = await client.GetDetailsAsync([1]);

        await Assert.That(result.Error!.Kind).IsEqualTo(WorkshopApiErrorKind.HttpStatus);
        await Assert.That(result.Error.StatusCode).IsEqualTo(status);
        await Assert.That(Handler.Requests.Count).IsEqualTo(2);
    }

    [Test]
    public async Task ATransientStatusThatRecovers_Succeeds()
    {
        var calls = 0;
        var client = Client((request, cancellationToken) =>
            ++calls == 1
                ? Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadGateway))
                : AnswerOkForEveryIdAsync(request, cancellationToken));

        var result = await client.GetDetailsAsync([1]);

        await Assert.That(result.IsSuccess).IsTrue();
        await Assert.That(Handler.Requests.Count).IsEqualTo(2);
    }

    [Test]
    [Arguments(HttpStatusCode.NotFound)]
    [Arguments(HttpStatusCode.BadRequest)]
    [Arguments(HttpStatusCode.Forbidden)]
    public async Task AClientError_IsNotRetried(HttpStatusCode status)
    {
        var client = Client(_ => new HttpResponseMessage(status));

        var result = await client.GetDetailsAsync([1]);

        await Assert.That(result.Error!.Kind).IsEqualTo(WorkshopApiErrorKind.HttpStatus);
        await Assert.That(Handler.Requests.Count).IsEqualTo(1);
    }
}