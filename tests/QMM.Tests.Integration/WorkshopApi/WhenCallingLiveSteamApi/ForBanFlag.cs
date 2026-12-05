using System.Globalization;
using System.Text.Json;

using QMM.Core.WorkshopApi.Models;

namespace QMM.Tests.Integration.WorkshopApi.WhenCallingLiveSteamApi;

/// <summary>
/// Against the real Steam Web API (nightly). QMM refuses items whose details carry <c>banned: 1</c>; this checks that
/// Steam still sends the <c>banned</c> flag (as 0 or 1) and the <c>ban_reason</c> text for an ordinary item.
/// </summary>
[Category("Live")]
public class ForBanFlag
{
    private const ulong DoubleBackpackSize = 3348894966;

    [Test]
    public async Task AnOrdinaryItem_CarriesBannedZero_AndABanReasonString()
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        using var form = new FormUrlEncodedContent(
        [
            new("itemcount", "1"),
            new("publishedfileids[0]", DoubleBackpackSize.ToString(CultureInfo.InvariantCulture)),
        ]);

        using var response = await http.PostAsync(
            new Uri(new WorkshopApiOptions().BaseAddress, SteamWebApiPaths.PublishedFileDetails),
            form);
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        var item = document.RootElement.GetProperty("response").GetProperty("publishedfiledetails")[0];
        await Assert.That(item.GetProperty("banned").ValueKind).IsEqualTo(JsonValueKind.Number);
        await Assert.That(item.GetProperty("banned").GetInt32()).IsEqualTo(0);
        await Assert.That(item.GetProperty("ban_reason").ValueKind).IsEqualTo(JsonValueKind.String);
    }
}