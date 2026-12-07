using System.Globalization;

using QMM.Core.GameDetection.Models;

namespace QMM.Tests.Unit.GameDetection.WhenReadingGameFacts;

public class ForSteamAppId
{
    [Test]
    public async Task TheTextAndTheNumber_AreTheSameId()
    {
        await Assert.That(QuasimorphGame.SteamAppIdText)
            .IsEqualTo(QuasimorphGame.SteamAppId.ToString(CultureInfo.InvariantCulture));
    }

}