using QMM.Core.Http.Services;
using QMM.Core.Workshop.Services;
using QMM.Core.WorkshopBrowser.Models;
using QMM.Core.WorkshopBrowser.Services;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenParsingPageMessages;

/// <summary>
/// Spec "In-page badges", JS → C#: <c>{type, id, title, url}</c>, the ID validated with <c>^\d{6,12}$</c>.
/// </summary>
public class ForBodies
{
    private readonly WorkshopPageMessageParser _parser = new(new WorkshopUrls(new QueryStringReader()));

    [Test]
    public async Task AUrlMessage_CarriesTheUrl()
    {
        var message = _parser.Parse("""{"type":"url","url":"https://steamcommunity.com/sharedfiles/filedetails/?id=3348894966"}""");

        await Assert.That(message).IsNotNull();
        await Assert.That(message!.Type).IsEqualTo(WorkshopPageMessageType.UrlChanged);
        await Assert.That(message.Url).IsEqualTo(new Uri("https://steamcommunity.com/sharedfiles/filedetails/?id=3348894966"));
    }

    [Test]
    public async Task AStringifiedMessage_IsUnwrappedOnce()
    {
        var message = _parser.Parse("\"{\\\"type\\\":\\\"add\\\",\\\"id\\\":\\\"3348894966\\\"}\"");

        await Assert.That(message).IsEqualTo(new WorkshopPageMessage(WorkshopPageMessageType.Add, 3348894966, null));
    }

    [Test]
    [Arguments("""{"type":"add","id":"3348894966"}""", 3348894966UL)]
    [Arguments("""{"type":"add","id":3348894966}""", 3348894966UL)]
    [Arguments("""{"type":"add","id":"12345"}""", null)]
    [Arguments("""{"type":"add","id":"1234567890123"}""", null)]
    [Arguments("""{"type":"add","id":"33488949x6"}""", null)]
    [Arguments("""{"type":"add","id":-3348894966}""", null)]
    [Arguments("""{"type":"add","id":true}""", null)]
    public async Task OnlyValidIds_AreKept(string body, ulong? id)
    {
        await Assert.That(_parser.Parse(body)!.Id).IsEqualTo(id);
    }

    [Test]
    [Arguments("""{"type":"url","url":"javascript:alert(1)"}""")]
    [Arguments("""{"type":"url","url":"/relative"}""")]
    [Arguments("""{"type":"url","url":42}""")]
    public async Task AUrlThatIsntAWebAddress_IsLeftOut(string body)
    {
        await Assert.That(_parser.Parse(body)!.Url).IsNull();
    }

    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments("not json")]
    [Arguments("[1,2]")]
    [Arguments("42")]
    [Arguments("\"just text\"")]
    [Arguments("""{"id":"3348894966"}""")]
    [Arguments("""{"type":""}""")]
    [Arguments("""{"type":7}""")]
    [Arguments("""{"type":"ready"}""")]
    [Arguments("""{"type":"ADD","id":"3348894966"}""")]
    public async Task AnythingElse_IsDropped(string? body)
    {
        await Assert.That(_parser.Parse(body)).IsNull();
    }

    [Test]
    public async Task AnErrorMessage_KeepsItsTextUpToTheLimit()
    {
        var body = $$"""{"type":"error","url":"https://steamcommunity.com/app/2059170/workshop/","error":"{{new string('e', 600)}}"}""";

        var message = _parser.Parse(body);

        await Assert.That(message!.Type).IsEqualTo(WorkshopPageMessageType.ScriptError);
        await Assert.That(message.Error).IsEqualTo(new string('e', WorkshopPageMessage.MaxErrorLength));
    }

    [Test]
    public async Task AnOversizedBody_IsDropped()
    {
        var body = $$"""{"type":"url","padding":"{{new string('x', 70_000)}}"}""";

        await Assert.That(_parser.Parse(body)).IsNull();
    }
}