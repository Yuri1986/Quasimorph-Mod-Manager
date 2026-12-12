using QMM.Core.GitHub.Models;

namespace QMM.Tests.Unit.GitHub.WhenReadingAssetChoice;

/// <summary>
/// The <c>assetPattern</c> text of state.json and the queue reads back as the choice that wrote it.
/// </summary>
public class ForStoredText
{
    [Test]
    [Arguments("Mod-*.zip")]
    [Arguments(":zipball")]
    public async Task TheText_RoundTrips(string text)
    {
        await Assert.That(GitHubAssetChoice.Parse(text)!.ToString()).IsEqualTo(text);
    }

    [Test]
    public async Task TheZipballText_IsTheSourceArchive()
    {
        await Assert.That(GitHubAssetChoice.Parse(":zipball")).IsEqualTo(GitHubAssetChoice.Zipball);
        await Assert.That(GitHubAssetChoice.Zipball.IsZipball).IsTrue();
    }

    [Test]
    public async Task AnyOtherText_IsAPattern()
    {
        var choice = GitHubAssetChoice.Parse("Mod-*.zip");

        await Assert.That(choice).IsEqualTo(GitHubAssetChoice.Pattern("Mod-*.zip"));
        await Assert.That(choice!.Glob).IsEqualTo("Mod-*.zip");
    }

    [Test]
    [Arguments(null)]
    [Arguments("")]
    public async Task NoText_RemembersNothing(string? text)
    {
        await Assert.That(GitHubAssetChoice.Parse(text)).IsNull();
    }

    [Test]
    public async Task TheZipballText_IsNoPattern()
    {
        await Assert.That(() => GitHubAssetChoice.Pattern(":zipball")).Throws<ArgumentException>();
    }
}