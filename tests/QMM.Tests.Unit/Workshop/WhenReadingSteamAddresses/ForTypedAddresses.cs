using QMM.Core.Http.Services;
using QMM.Core.Workshop.Services;

namespace QMM.Tests.Unit.Workshop.WhenReadingSteamAddresses;

public class ForTypedAddresses
{
    private readonly WorkshopUrls _urls = new(new QueryStringReader());

    [Test]
    [Arguments("https://steamcommunity.com/sharedfiles/filedetails/?id=3348894966", 3348894966UL)]
    [Arguments("https://WWW.SteamCommunity.com/workshop/filedetails/?id=42", 42UL)]
    [Arguments("http://steamcommunity.com/sharedfiles/filedetails?searchtext=x&ID=1234567890123", 1234567890123UL)]
    [Arguments("https://steamcommunity.com/sharedfiles/filedetails/?%69d=%31%32%33", 123UL)]
    public async Task ADetailPage_GivesItsId_WithAnyNumberOfDigits(string address, ulong expected)
    {
        await Assert.That(_urls.TryGetItemId(new Uri(address), out var id)).IsTrue();
        await Assert.That(id).IsEqualTo(expected);
    }

    [Test]
    [Arguments("https://steamcommunity.com/app/2059170/workshop/?id=3348894966")]
    [Arguments("https://store.steampowered.com/sharedfiles/filedetails/?id=3348894966")]
    [Arguments("https://steamcommunity.com/sharedfiles/filedetails/?id=0")]
    [Arguments("https://steamcommunity.com/sharedfiles/filedetails/?id=abc&id=3348894966")]
    [Arguments("https://steamcommunity.com/sharedfiles/filedetails/?id=3348894966%0A")]
    public async Task OtherAddresses_GiveNoId(string address)
    {
        await Assert.That(_urls.TryGetItemId(new Uri(address), out _)).IsFalse();
    }

    [Test]
    public async Task AParameterWithoutAValue_IsSkipped()
    {
        await Assert.That(_urls.TryGetItemId(new Uri("https://steamcommunity.com/sharedfiles/filedetails/?id&id=123"), out var id)).IsTrue();
        await Assert.That(id).IsEqualTo(123UL);
    }

    [Test]
    [Arguments("1", true)]
    [Arguments("12345678901234", true)]
    [Arguments("0", false)]
    [Arguments("12a", false)]
    [Arguments("99999999999999999999999", false)]
    [Arguments("123\n", false)]
    public async Task ATypedId_IsAnyPositiveNumber(string text, bool valid)
    {
        await Assert.That(_urls.TryParseItemId(text, out _)).IsEqualTo(valid);
    }

    [Test]
    [Arguments("https://steamcommunity.com/", true)]
    [Arguments("https://www.steamcommunity.com/x", true)]
    [Arguments("https://evilsteamcommunity.com/", false)]
    [Arguments("https://steamcommunity.com.evil.example/", false)]
    public async Task OnlySteamCommunityAndItsWwwHost_AreSteamCommunity(string address, bool expected)
    {
        await Assert.That(_urls.IsSteamCommunityHost(new Uri(address))).IsEqualTo(expected);
    }
}