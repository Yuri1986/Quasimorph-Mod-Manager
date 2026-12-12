using QMM.Core.Http.Services;
using QMM.Core.Workshop.Services;

namespace QMM.Tests.Unit.Workshop.WhenReadingSteamAddresses;

public class ForBrowserPages
{
    private readonly WorkshopUrls _urls = new(new QueryStringReader());

    [Test]
    [Arguments("https://steamcommunity.com/sharedfiles/filedetails/?id=3348894966", 3348894966UL)]
    [Arguments("https://steamcommunity.com/app/2059170/workshop/?id=123456", 123456UL)]
    [Arguments("https://steamcommunity.com/sharedfiles/filedetails/?%69d=%33%33%34%38%38%39", 334889UL)]
    public async Task TheFirstIdParameter_IsReadOnAnyPath_Unescaped(string address, ulong expected)
    {
        await Assert.That(_urls.TryGetPageItemId(new Uri(address), out var id)).IsTrue();
        await Assert.That(id).IsEqualTo(expected);
    }

    [Test]
    [Arguments("https://steamcommunity.com/sharedfiles/filedetails/?id=12345")]
    [Arguments("https://steamcommunity.com/sharedfiles/filedetails/?id=1234567890123")]
    [Arguments("https://steamcommunity.com/sharedfiles/filedetails/?id&id=3348894966")]
    [Arguments("https://steamcommunity.com/sharedfiles/filedetails/?id=3348894966%0A")]
    public async Task IdsOutsideSixToTwelveDigits_OrABareFirstParameter_GiveNoId(string address)
    {
        await Assert.That(_urls.TryGetPageItemId(new Uri(address), out _)).IsFalse();
    }

    [Test]
    [Arguments("000000", true)]
    [Arguments("123456789012", true)]
    [Arguments("12345", false)]
    [Arguments("1234567890123", false)]
    [Arguments("123456\n", false)]
    public async Task APageId_HasSixToTwelveDigits(string text, bool valid)
    {
        await Assert.That(_urls.TryParsePageItemId(text, out _)).IsEqualTo(valid);
    }

    [Test]
    [Arguments("https://steamcommunity.com/sharedfiles/filedetails", true)]
    [Arguments("https://steamcommunity.com/WORKSHOP/FileDetails/", true)]
    [Arguments("https://steamcommunity.com/sharedfiles/filedetails/changelog/1", false)]
    public async Task DetailPaths_AreComparedWithoutCaseOrSlashes(string address, bool expected)
    {
        await Assert.That(_urls.IsDetailPath(new Uri(address))).IsEqualTo(expected);
    }
}