using System.Net;
using System.Text;

using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.Http.Services;
using QMM.Core.Workshop.Services;
using QMM.Core.WorkshopRequirements.Models;
using QMM.Core.WorkshopRequirements.Services;
using QMM.Tests.Common.Http.Services;

namespace QMM.Tests.Integration.WorkshopRequirements.WhenReplayingDetailPages;

/// <summary>
/// The page reader over the same trimmed detail pages the Workshop script tests use.
/// </summary>
public class ForFixturePages
{
    private static string Fixture(string name) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "SteamPages", name));

    private static WorkshopRequiredItemsClient Client(string html) =>
        new(
            new HttpRequestTimeout(new StubHttpClientFactory(new StubHttpMessageHandler(_ =>
                new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(html, Encoding.UTF8, "text/html") })), TimeProvider.System),
            new WorkshopRequiredItemsPageParser(new WorkshopUrls(new QueryStringReader()), new WorkshopAddresses()),
            new WorkshopAddresses(),
            new WorkshopRequirementsOptions(),
            NullLogger<WorkshopRequiredItemsClient>.Instance);

    [Test]
    public async Task TheDetailPage_ListsItsThreeRequiredItems()
    {
        var lookup = await Client(Fixture("detail-3842888790.html")).GetAsync(3842888790);

        await Assert.That(lookup.Status).IsEqualTo(WorkshopRequiredItemsStatus.Found);
        await Assert.That(lookup.Items.Select(item => item.Id)).IsEquivalentTo(
            [3732022272UL, 3776322157UL, 3782563603UL],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(lookup.Items[0].Title).IsEqualTo("Fixture Required One");
    }

    [Test]
    public async Task ThePlainPage_HasNone()
    {
        var lookup = await Client(Fixture("detail-plain.html")).GetAsync(3754620214);

        await Assert.That(lookup.Status).IsEqualTo(WorkshopRequiredItemsStatus.Found);
        await Assert.That(lookup.Items).IsEmpty();
    }
}