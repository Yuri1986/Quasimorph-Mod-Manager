using QMM.Core.GitHub.Models;
using QMM.Core.GitHub.Services;
using QMM.Tests.Common.Archives.Services;
using QMM.Tests.Common.GitHub.Services;

namespace QMM.Tests.Unit.GitHub.WhenSelectingAsset;

public class ForRelease
{
    private readonly GitHubAssetSelector _selector = new(new ArchiveExtractorBuilder().Build());

    [Test]
    public async Task OneArchive_IsUsed_AndOtherFilesDontCount()
    {
        var release = new GitHubReleaseBuilder().Assets("readme.txt", "Mod-1.0.zip").Build();

        var selection = _selector.Select(release, null);

        await Assert.That(((GitHubAssetSelected)selection).Asset.Name).IsEqualTo("Mod-1.0.zip");
    }

    [Test]
    public async Task SeveralArchives_WithoutAPattern_AreOfferedToChooseFrom()
    {
        var release = new GitHubReleaseBuilder().Assets("Mod-1.0.zip", "Mod-1.0-linux.tar.gz").Build();

        var selection = _selector.Select(release, null);

        await Assert.That(((GitHubAssetChoiceNeeded)selection).Candidates.Select(asset => asset.Name)).IsEquivalentTo(["Mod-1.0.zip", "Mod-1.0-linux.tar.gz"]);
    }

    [Test]
    public async Task AcceptanceTestTwentySix_TheRememberedPattern_PicksTheNextRelease_WithoutAsking()
    {
        var release = new GitHubReleaseBuilder().Tag("v2.0").Assets("Mod-2.0.zip", "Mod-2.0-linux.tar.gz").Build();

        var selection = _selector.Select(release, GitHubAssetChoice.Pattern("Mod-*.zip"));

        await Assert.That(((GitHubAssetSelected)selection).Asset.Name).IsEqualTo("Mod-2.0.zip");
    }

    [Test]
    public async Task APatternMatchingSeveral_AsksAgain()
    {
        var release = new GitHubReleaseBuilder().Assets("Mod-2.0.zip", "Mod-2.0-debug.zip").Build();

        var selection = _selector.Select(release, GitHubAssetChoice.Pattern("Mod-*.zip"));

        await Assert.That(((GitHubAssetChoiceNeeded)selection).Candidates.Count).IsEqualTo(2);
    }

    [Test]
    public async Task APatternMatchingNone_AsksAgain()
    {
        var release = new GitHubReleaseBuilder().Assets("Renamed-2.0.zip", "Renamed-2.0.tar.gz").Build();

        var selection = _selector.Select(release, GitHubAssetChoice.Pattern("Mod-*.zip"));

        await Assert.That(selection).IsTypeOf<GitHubAssetChoiceNeeded>();
    }

    [Test]
    public async Task NoArchive_LeavesNothingToChoose_SoTheSourceArchiveIsOffered()
    {
        var release = new GitHubReleaseBuilder().Assets("notes.txt").Build();

        var selection = _selector.Select(release, null);

        await Assert.That(selection).IsTypeOf<GitHubNoArchiveFound>();
    }

    [Test]
    public async Task ARememberedSourceArchive_IsUsedAgain_WhileThereIsStillNoArchive()
    {
        var release = new GitHubReleaseBuilder().Build();

        var selection = _selector.Select(release, GitHubAssetChoice.Zipball);

        await Assert.That(selection).IsTypeOf<GitHubZipballSelected>();
    }

    [Test]
    public async Task ARememberedSourceArchive_GivesWayToARealArchive()
    {
        var release = new GitHubReleaseBuilder().Assets("Mod-3.0.zip").Build();

        var selection = _selector.Select(release, GitHubAssetChoice.Zipball);

        await Assert.That(((GitHubAssetSelected)selection).Asset.Name).IsEqualTo("Mod-3.0.zip");
    }

    [Test]
    public async Task TheDownloadOfAnAsset_CarriesItsPattern_AndASafeFileName()
    {
        var release = new GitHubReleaseBuilder().Assets("Mod 1.0 (final).zip").Build();

        var target = _selector.ForAsset(release.Assets[0]);

        await Assert.That(target.FileName).IsEqualTo("Mod_1.0__final_.zip");
        await Assert.That(target.AssetChoice).IsEqualTo(GitHubAssetChoice.Pattern("Mod * (final).zip"));
        await Assert.That(target.AssetChoice.IsZipball).IsFalse();
    }

    [Test]
    public async Task TheSourceArchive_IsAZipNamedAfterTheRepositoryAndTag()
    {
        var release = new GitHubReleaseBuilder().Tag("v1.2").Build();

        var target = _selector.ForZipball("repo", release);

        await Assert.That(target.FileName).IsEqualTo("repo-v1.2.zip");
        await Assert.That(target.Url).IsEqualTo(release.ZipballUrl);
        await Assert.That(target.AssetChoice).IsEqualTo(GitHubAssetChoice.Zipball);
        await Assert.That(target.AssetChoice.ToString()).IsEqualTo(":zipball");
    }
}