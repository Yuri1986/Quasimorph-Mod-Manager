using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Settings.WhenValidatingSetting;

public class ForWorkshopStartPage : ValidatorTestBase
{
    [Test]
    [Arguments("https://steamcommunity.com/app/2059170/workshop/")]
    [Arguments("https://steamcommunity.com/workshop/browse/?appid=2059170")]
    [Arguments("http://STEAMCOMMUNITY.com/")]
    [Arguments("https://www.steamcommunity.com/workshop/browse/?appid=2059170")]
    public async Task SteamCommunityUrl_IsValid(string page)
    {
        var result = Validate(SettingKey.WorkshopStartPage, new QmmSettings { WorkshopStartPage = page });

        await Assert.That(result.IsValid).IsTrue();
    }

    [Test]
    [Arguments("https://example.com/")]
    [Arguments("https://steamcommunity.com.example.com/")]
    [Arguments("https://shop.steamcommunity.com/")]
    [Arguments("ftp://steamcommunity.com/")]
    [Arguments("steamcommunity.com/app/2059170/workshop/")]
    public async Task OtherUrl_IsInvalid(string page)
    {
        var result = Validate(SettingKey.WorkshopStartPage, new QmmSettings { WorkshopStartPage = page });

        await Assert.That(result.Reason).IsEqualTo($"Workshop browser start page: {page} isn't a steamcommunity.com URL");
    }

    [Test]
    public async Task NotSet_IsInvalid()
    {
        var result = Validate(SettingKey.WorkshopStartPage, new QmmSettings());

        await Assert.That(result.Reason).IsEqualTo("Workshop browser start page: not set");
    }
}