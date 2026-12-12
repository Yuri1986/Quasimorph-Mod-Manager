using QMM.Core.GitHub.Models;
using QMM.Core.Library.Models;

namespace QMM.Tests.Unit.GitHub.WhenTrackingReleaseMod;

public class ForRecordedSources
{
    private static readonly GitHubModSource Source = new("Owner", "Repo", "Mod-*.zip", "v1", null, false);

    private static ModStateEntry Entry(ModSource source, string folder = "Folder") =>
        new(folder, "Title", "Mod", source, null, DateTimeOffset.UnixEpoch);

    [Test]
    public async Task TheSameRepository_IsTheSameMod_WhenTheReleaseHoldsOneMod()
    {
        var mod = new GitHubReleaseModSource("x", Source, GitHubReleaseShape.SingleMod, StringComparison.Ordinal);

        await Assert.That(mod.IsSameMod(Entry(Source with { Owner = "owner", Repo = "REPO", Tag = "v0" }))).IsTrue();
        await Assert.That(mod.IsSameMod(Entry(Source with { IncludePrerelease = true }))).IsTrue();
        await Assert.That(mod.IsSameMod(Entry(Source with { Repo = "Other" }))).IsFalse();
        await Assert.That(mod.IsSameMod(Entry(new WorkshopModSource(1)))).IsFalse();
    }

    [Test]
    public async Task AModPack_NeverReusesTheRepositorysFolder_OnAFirstInstall()
    {
        var mod = new GitHubReleaseModSource("x", Source, GitHubReleaseShape.ModPack, StringComparison.Ordinal);

        await Assert.That(mod.IsSameMod(Entry(Source))).IsFalse();
    }

    [Test]
    public async Task AnUpdate_ReusesOnlyTheUpdatedModsOwnFolder()
    {
        var mod = new GitHubReleaseModSource("x", Source, GitHubReleaseShape.SingleMod, StringComparison.Ordinal, TrackedFolder: "Zeta");

        await Assert.That(mod.IsSameMod(Entry(Source, "Zeta"))).IsTrue();
        await Assert.That(mod.IsSameMod(Entry(Source, "Alpha"))).IsFalse();
        await Assert.That(mod.IsSameMod(Entry(Source with { IncludePrerelease = true }, "Alpha"))).IsFalse();
        await Assert.That(mod.IsSameMod(Entry(Source with { Repo = "Other" }, "Zeta"))).IsFalse();
    }

    [Test]
    public async Task AnUpdateOfAModPacksMod_ReusesOnlyItsOwnFolder_CaseIgnoredWhereTheOsIgnoresIt()
    {
        var mod = new GitHubReleaseModSource("x", Source, GitHubReleaseShape.ModPack, StringComparison.OrdinalIgnoreCase, TrackedFolder: "My Mod");

        await Assert.That(mod.IsSameMod(Entry(Source, "my mod"))).IsTrue();
        await Assert.That(mod.IsSameMod(Entry(Source with { Owner = "OWNER", Repo = "repo" }, "My Mod"))).IsTrue();
        await Assert.That(mod.IsSameMod(Entry(Source, "Mod"))).IsFalse();
        await Assert.That(mod.IsSameMod(Entry(Source with { Repo = "Other" }, "My Mod"))).IsFalse();
        await Assert.That(mod.IsSameMod(Entry(new ManualModSource(), "My Mod"))).IsFalse();
    }

    [Test]
    public async Task WhereTheOsComparesPathsExactly_AnotherCaseOfTheTrackedFolder_IsAnotherMod()
    {
        var mod = new GitHubReleaseModSource("x", Source, GitHubReleaseShape.ModPack, StringComparison.Ordinal, TrackedFolder: "My Mod");

        await Assert.That(mod.IsSameMod(Entry(Source, "My Mod"))).IsTrue();
        await Assert.That(mod.IsSameMod(Entry(Source, "my mod"))).IsFalse();
        await Assert.That(mod.IsSameMod(Entry(Source with { Owner = "OWNER", Repo = "repo" }, "My Mod"))).IsTrue();
    }

    [Test]
    public async Task ItNumbersLikeAnArchive_AndAdoptsNothing()
    {
        var mod = new GitHubReleaseModSource("x", Source, GitHubReleaseShape.SingleMod, StringComparison.Ordinal);

        await Assert.That(mod.GetNumberedFolderName("Mod", 2)).IsEqualTo("Mod-2");
        await Assert.That(mod.AdoptsByUniqueModName).IsFalse();
        await Assert.That(mod.IsOwnFolderName("Repo")).IsFalse();
        await Assert.That(mod.GetNewFolderName(new ModManifest("Mod", [], []))).IsEmpty();
    }
}