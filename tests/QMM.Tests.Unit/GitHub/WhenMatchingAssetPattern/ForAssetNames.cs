using QMM.Core.GitHub.Models;
using QMM.Core.GitHub.Services;
using QMM.Tests.Common.Archives.Services;
using QMM.Tests.Common.GitHub.Services;

namespace QMM.Tests.Unit.GitHub.WhenMatchingAssetPattern;

public class ForAssetNames
{
    private readonly GitHubAssetSelector _selector = new(new ArchiveExtractorBuilder().Build());

    [Test]
    [Arguments("MyMod-*.zip", "MyMod-2.0.0.zip", true)]
    [Arguments("MyMod-*.zip", "mymod-2.0.0.ZIP", true)]
    [Arguments("MyMod-*.zip", "MyMod-.zip", false)]
    [Arguments("MyMod-*.zip", "MyMod-2.0.0.tar.gz", false)]
    [Arguments("MyMod-*.zip", "OtherMod-2.0.0.zip", false)]
    [Arguments("My.Mod-*.zip", "MyXMod-1.zip", false)]
    [Arguments("MyMod.zip", "MyMod.zip", true)]
    [Arguments("*.zip", "1.3.zip", true)]
    [Arguments("*-linux.zip", "2.0-linux.zip", true)]
    [Arguments("*.zip", ".zip", false)]
    public async Task AWildcardStandsForOneOrMoreCharacters(string pattern, string name, bool expected)
    {
        // A second archive the pattern doesn't match, so only a match picks the asset.
        var release = new GitHubReleaseBuilder().Assets(name, "unrelated.tgz").Build();

        var selection = _selector.Select(release, GitHubAssetChoice.Pattern(pattern));

        await Assert.That((selection as GitHubAssetSelected)?.Asset.Name == name).IsEqualTo(expected);
    }

    [Test]
    [Arguments("mod.zip", true)]
    [Arguments("mod.TAR.GZ", true)]
    [Arguments("mod.tgz", true)]
    [Arguments("mod.7z", false)]
    [Arguments("mod.dll", false)]
    [Arguments(".zip", false)]
    public async Task OnlyZipAndTarGzAreArchives(string name, bool expected)
    {
        var release = new GitHubReleaseBuilder().Assets(name).Build();

        var selection = _selector.Select(release, null);

        await Assert.That((selection as GitHubAssetSelected)?.Asset.Name == name).IsEqualTo(expected);
    }
}