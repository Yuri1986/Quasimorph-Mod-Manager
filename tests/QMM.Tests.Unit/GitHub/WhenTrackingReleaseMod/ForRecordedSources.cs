using QMM.Core.GitHub.Models;
using QMM.Core.Library.Models;

namespace QMM.Tests.Unit.GitHub.WhenTrackingReleaseMod;

public class ForRecordedSources
{
    private static readonly GitHubModSource Source = new("Owner", "Repo", "Mod-*.zip", "v1", null, false);

    [Test]
    public async Task TheSameRepository_IsTheSameMod_WhenTheReleaseHoldsOneMod()
    {
        var mod = new GitHubReleaseModSource("x", Source, IsOnlyModOfRelease: true);

        await Assert.That(mod.IsSameMod(Source with { Owner = "owner", Repo = "REPO", Tag = "v0" })).IsTrue();
        await Assert.That(mod.IsSameMod(Source with { Repo = "Other" })).IsFalse();
        await Assert.That(mod.IsSameMod(new WorkshopModSource(1))).IsFalse();
    }

    [Test]
    public async Task AModPack_NeverReusesTheRepositorysFolder()
    {
        var mod = new GitHubReleaseModSource("x", Source, IsOnlyModOfRelease: false);

        await Assert.That(mod.IsSameMod(Source)).IsFalse();
    }

    [Test]
    public async Task ItNumbersLikeAnArchive_AndAdoptsNothing()
    {
        var mod = new GitHubReleaseModSource("x", Source, true);

        await Assert.That(mod.GetNumberedFolderName("Mod", 2)).IsEqualTo("Mod-2");
        await Assert.That(mod.AdoptsByUniqueModName).IsFalse();
        await Assert.That(mod.IsOwnFolderName("Repo")).IsFalse();
        await Assert.That(mod.GetNewFolderName(new ModManifest("Mod", [], []))).IsEmpty();
    }
}