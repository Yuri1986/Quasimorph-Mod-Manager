using QMM.Core.GitHub.Models;
using QMM.Core.GitHub.Services;
using QMM.Tests.Common.Archives.Services;
using QMM.Tests.Common.GitHub.Services;

namespace QMM.Tests.Unit.GitHub.WhenChoosingReleaseFile;

public class ForTargetChooser
{
    private readonly ScriptedGitHubChoices _choices = new();
    private readonly GitHubTargetChooser _chooser;

    public ForTargetChooser()
    {
        _chooser = new GitHubTargetChooser(new GitHubAssetSelector(new ArchiveExtractorBuilder().Build()), _choices);
    }

    [Test]
    public async Task TheOnlyArchive_IsChosenWithoutAsking()
    {
        var release = new GitHubReleaseBuilder().Assets("Mod-1.0.zip").Build();

        var choice = await _chooser.ChooseAsync("o/r", "r", release, null);

        await Assert.That(choice.Status).IsEqualTo(GitHubTargetChoiceStatus.Chosen);
        await Assert.That(choice.DisplayName).IsEqualTo("Mod-1.0.zip");
        await Assert.That(choice.Target!.AssetChoice).IsEqualTo(GitHubAssetChoice.Pattern("Mod-*.zip"));
        await Assert.That(_choices.AssetQuestions).IsEmpty();
        await Assert.That(_choices.ZipballQuestions).IsEmpty();
    }

    [Test]
    public async Task ARememberedSourceArchive_IsChosenWithoutAsking()
    {
        var release = new GitHubReleaseBuilder().Tag("v1").Build();

        var choice = await _chooser.ChooseAsync("o/r", "r", release, GitHubAssetChoice.Zipball);

        await Assert.That(choice.IsChosen).IsTrue();
        await Assert.That(choice.Target!.AssetChoice.IsZipball).IsTrue();
        await Assert.That(choice.DisplayName).IsEqualTo(GitHubTargetChooser.ZipballDisplayName);
        await Assert.That(_choices.ZipballQuestions).IsEmpty();
    }

    [Test]
    public async Task SeveralArchives_AskWhichOne()
    {
        var release = new GitHubReleaseBuilder().Assets("Mod-1.0-windows.zip", "Mod-1.0-linux.tar.gz").Build();
        _choices.ChooseAsset = candidates => candidates[1];

        var choice = await _chooser.ChooseAsync("o/r", "r", release, null);

        await Assert.That(_choices.AssetQuestions.Single().Count).IsEqualTo(2);
        await Assert.That(choice.DisplayName).IsEqualTo("Mod-1.0-linux.tar.gz");
        await Assert.That(_choices.ZipballQuestions).IsEmpty();
    }

    [Test]
    public async Task ACancelledChoice_SaysNoAssetWasChosen_AndDoesntOfferTheSourceArchive()
    {
        var release = new GitHubReleaseBuilder().Assets("a.zip", "b.zip").Build();

        var choice = await _chooser.ChooseAsync("o/r", "r", release, null);

        await Assert.That(choice.Status).IsEqualTo(GitHubTargetChoiceStatus.NoAssetChosen);
        await Assert.That(choice.IsChosen).IsFalse();
        await Assert.That(_choices.ZipballQuestions).IsEmpty();
    }

    [Test]
    public async Task NoArchive_OffersTheSourceArchive()
    {
        var release = new GitHubReleaseBuilder().Tag("v1").Build();
        _choices.AcceptZipball = true;

        var choice = await _chooser.ChooseAsync("o/r", "r", release, null);

        await Assert.That(_choices.ZipballQuestions).IsEquivalentTo(["o/r"]);
        await Assert.That(choice.Target!.AssetChoice.IsZipball).IsTrue();
        await Assert.That(choice.Target.FileName).IsEqualTo("r-v1.zip");
    }

    [Test]
    public async Task ADeclinedSourceArchive_SaysThereIsNoArchive()
    {
        var release = new GitHubReleaseBuilder().Tag("v1").Build();

        var choice = await _chooser.ChooseAsync("o/r", "r", release, null);

        await Assert.That(choice.Status).IsEqualTo(GitHubTargetChoiceStatus.NoArchive);
        await Assert.That(choice.Target).IsNull();
    }
}