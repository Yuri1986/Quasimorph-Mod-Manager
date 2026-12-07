using QMM.Core.Http.Services;
using QMM.Core.Workshop.Services;
using QMM.Core.WorkshopBrowser.Models;
using QMM.Core.WorkshopBrowser.Services;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenParsingPageMessages;

/// <summary>
/// Spec "Required items": the page script posts a detail page's required items as <c>required: [{id, title}]</c>.
/// </summary>
public class ForRequiredItems
{
    private readonly WorkshopPageMessageParser _parser = new(new WorkshopUrls(new QueryStringReader()));

    [Test]
    public async Task ObjectsWithIdsAndTitles_AreRead()
    {
        var message = _parser.Parse(
            """{"type":"required","id":"3842888790","required":[{"id":"3732022272","title":"Visible Augments"},{"id":"3776322157","title":"Squad: More operatives"}]}""");

        await Assert.That(message!.Type).IsEqualTo(WorkshopPageMessage.RequiredItemsType);
        await Assert.That(message.Id).IsEqualTo(3842888790UL);
        await Assert.That(message.RequiredItems!).IsEquivalentTo(
            [new WorkshopRequiredItem(3732022272, "Visible Augments"), new WorkshopRequiredItem(3776322157, "Squad: More operatives")]);
    }

    [Test]
    public async Task PlainIds_AreReadWithoutTitles()
    {
        var message = _parser.Parse("""{"type":"required","id":"3842888790","required":["3732022272",3782563603]}""");

        await Assert.That(message!.RequiredItems!).IsEquivalentTo(
            [new WorkshopRequiredItem(3732022272, string.Empty), new WorkshopRequiredItem(3782563603, string.Empty)]);
    }

    [Test]
    public async Task InvalidAndRepeatedIds_AreDropped()
    {
        var message = _parser.Parse(
            """{"type":"required","id":"3842888790","required":[{"id":"12"},{"title":"no id"},"x",{"id":"3732022272"},{"id":"3732022272","title":"again"}]}""");

        await Assert.That(message!.RequiredItems!).IsEquivalentTo([new WorkshopRequiredItem(3732022272, string.Empty)]);
    }

    [Test]
    public async Task AnEmptyList_MeansNoRequiredItems()
    {
        var message = _parser.Parse("""{"type":"required","id":"3842888790","required":[]}""");

        await Assert.That(message!.RequiredItems!).IsEmpty();
    }

    [Test]
    [Arguments("""{"type":"add","id":"3842888790"}""")]
    [Arguments("""{"type":"required","id":"3842888790","required":"3732022272"}""")]
    public async Task WithoutAList_ThereAreNone(string body)
    {
        var message = _parser.Parse(body);

        await Assert.That(message!.RequiredItems).IsNull();
    }
}