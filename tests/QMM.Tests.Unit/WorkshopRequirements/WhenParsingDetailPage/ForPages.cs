using QMM.Core.Http.Services;
using QMM.Core.Workshop.Services;
using QMM.Core.WorkshopBrowser.Models;
using QMM.Core.WorkshopRequirements.Models;
using QMM.Core.WorkshopRequirements.Services;

namespace QMM.Tests.Unit.WorkshopRequirements.WhenParsingDetailPage;

/// <summary>
/// Trimmed page shapes as the weekly markup check sees them (structure only, invented titles).
/// </summary>
public class ForPages
{
    private const ulong Own = 3842888790;

    private const string DetailWithRequiredItems = """
        <html><body>
          <div class="workshopItemDetailsHeader"><div class="workshopItemTitle">Fixture Patch</div></div>
          <a id="SubscribeItemBtn" class="btn_green_white_innerfade"><span>Subscribe</span></a>
          <div class="sidebar"><div class="panel">
            <div class="rightSectionTopTitle condensed">Required items</div>
            <div class="requiredItemsContainer" id="RequiredItems">
              <a href="https://steamcommunity.com/workshop/filedetails/?id=3732022272" target="_blank"><div class="requiredItem"> Fixture &amp; Required   One </div></a>
              <div class="wrapper"><a href="https://steamcommunity.com/workshop/filedetails/?id=3776322157"><div class="requiredItem">Two</div></a></div>
              <a href="https://steamcommunity.com/workshop/filedetails/?id=3732022272"><div class="requiredItem">One again</div></a>
              <a href="https://steamcommunity.com/workshop/filedetails/?id=3842888790"><div class="requiredItem">Itself</div></a>
            </div>
          </div></div>
          <div class="workshop_item_more_from_author">
            <a href="https://steamcommunity.com/sharedfiles/filedetails/?id=3754620214"><div class="workshopItemTitle">Other Mod</div></a>
          </div>
        </body></html>
        """;

    private readonly WorkshopRequiredItemsPageParser _parser = new(new WorkshopUrls(new QueryStringReader()), new WorkshopAddresses());

    [Test]
    public async Task TheContainersLinks_AreTheRequiredItems_OnceEach_WithoutItself_OrTheAuthorsOtherMods()
    {
        var lookup = _parser.Parse(Own, DetailWithRequiredItems);

        await Assert.That(lookup.Status).IsEqualTo(WorkshopRequiredItemsStatus.Found);
        await Assert.That(lookup.Items).IsEquivalentTo(
            [new WorkshopRequiredItem(3732022272, "Fixture & Required One"), new WorkshopRequiredItem(3776322157, "Two")],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task TheClassAloneFindsTheContainer()
    {
        var html = """<div><a id="SubscribeItemBtn"></a><div class="requiredItems"><a href="https://steamcommunity.com/sharedfiles/filedetails/?searchtext=&amp;id=55555555"><div>Five</div></a></div></div>""";

        var lookup = _parser.Parse(Own, html);

        await Assert.That(lookup.Items.Single()).IsEqualTo(new WorkshopRequiredItem(55555555, "Five"));
    }

    [Test]
    public async Task OnlyTagsOfTheContainersName_CountTowardsItsEnd()
    {
        var html = """<div id="RequiredItems"><divider></divider><DIV class="x"><a href="https://steamcommunity.com/workshop/filedetails/?id=55555555">Five</a></Div><span></span><a href="https://steamcommunity.com/workshop/filedetails/?id=66666666">Six</a></div><a href="https://steamcommunity.com/workshop/filedetails/?id=77777777">Seven</a>""";

        var lookup = _parser.Parse(Own, html);

        await Assert.That(lookup.Items.Select(item => item.Id)).IsEquivalentTo(
            [55555555UL, 66666666UL],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task ALinkWhoseIdIsNotAWorkshopPageId_IsSkipped()
    {
        // The same rule as the page script's IDs: 6 to 12 digits.
        var html = """<div id="RequiredItems"><a href="https://steamcommunity.com/workshop/filedetails/?id=12345">Short</a><a href="https://steamcommunity.com/workshop/filedetails/?id=1234567890123">Long</a><a href="https://steamcommunity.com/workshop/filedetails/?id=123456">Shortest</a><a href="https://steamcommunity.com/workshop/filedetails/?id=123456789012">Longest</a></div>""";

        var lookup = _parser.Parse(Own, html);

        await Assert.That(lookup.Items.Select(item => item.Id)).IsEquivalentTo(
            [123456UL, 123456789012UL],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task ALinkIsReadLikeThePageScriptReadsIt_FirstIdParameter_OnARealDetailPath()
    {
        // IWorkshopUrls.IsDetailPath and TryGetPageItemId, the rule of workshop.js's itemIdOf.
        var html = """
            <div id="RequiredItems">
              <a href="https://steamcommunity.com/sharedfiles/filedetails/?id=12345&amp;id=3900000003">Second id</a>
              <a href="https://steamcommunity.com/foo/notfiledetails/?id=3900000004">Not a detail path</a>
              <a href="https://steamcommunity.com/sharedfiles/filedetails/?id=3900000005">Plain</a>
              <a href="https://steamcommunity.com/workshop/filedetails/?searchtext=x&amp;l=english&amp;id=3900000006">Escaped parameters</a>
              <a href="https://steamcommunity.com/workshop/filedetails/?searchtext=x&l=english&id=3900000007">Bare parameters</a>
              <a href="/sharedfiles/filedetails/?id=3900000008">Relative</a>
            </div>
            """;

        var lookup = _parser.Parse(Own, html);

        await Assert.That(lookup.Items.Select(item => item.Id)).IsEquivalentTo(
            [3900000005UL, 3900000006UL, 3900000007UL, 3900000008UL],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task ALargeBodyOfUnclosedTags_IsReadInLinearTime()
    {
        var html = """<div id="RequiredItems">""" + string.Concat(Enumerable.Repeat("<b ", 700_000)) + "></div>";

        var watch = System.Diagnostics.Stopwatch.StartNew();
        var lookup = _parser.Parse(Own, html);
        watch.Stop();

        await Assert.That(lookup.Status).IsEqualTo(WorkshopRequiredItemsStatus.Found);
        await Assert.That(lookup.Items).IsEmpty();
        await Assert.That(watch.Elapsed).IsLessThan(TimeSpan.FromSeconds(10));
    }

    [Test]
    public async Task ADetailPageWithoutTheSection_HasNoRequiredItems()
    {
        var html = """<div class="workshopItemTitle">Plain</div><a id="SubscribeItemBtn" href="#">Subscribe</a>""";

        var lookup = _parser.Parse(Own, html);

        await Assert.That(lookup.Status).IsEqualTo(WorkshopRequiredItemsStatus.Found);
        await Assert.That(lookup.Items).IsEmpty();
    }

    [Test]
    public async Task SteamsTooManyRequestsPage_IsRateLimited_NotNoRequirements()
    {
        var html = """<html><body><div class="error_ctn"><h3>You've made too many requests recently. Please wait and try your request again later.</h3></div></body></html>""";

        var lookup = _parser.Parse(Own, html);

        await Assert.That(lookup.Status).IsEqualTo(WorkshopRequiredItemsStatus.RateLimited);
        await Assert.That(lookup.Items).IsEmpty();
    }

    [Test]
    public async Task ADetailPageMentioningTooManyRequests_IsStillADetailPage()
    {
        var html = """<a id="SubscribeItemBtn"></a><div class="workshopItemDescription">Fixes too many requests to the server.</div>""";

        await Assert.That(_parser.Parse(Own, html).Status).IsEqualTo(WorkshopRequiredItemsStatus.Found);
    }

    [Test]
    public async Task AnyOtherPage_IsUnknown()
    {
        var html = """<html><body><h2>Error</h2><p>There was a problem accessing the item. Please try again.</p></body></html>""";

        var lookup = _parser.Parse(Own, html);

        await Assert.That(lookup.Status).IsEqualTo(WorkshopRequiredItemsStatus.Unknown);
        await Assert.That(lookup.Error).IsNotNull();
    }
}