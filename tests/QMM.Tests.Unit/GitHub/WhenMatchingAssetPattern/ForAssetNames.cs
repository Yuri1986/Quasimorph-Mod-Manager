using QMM.Core.GitHub.Services;
using QMM.Tests.Common.Archives.Services;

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
        await Assert.That(_selector.Matches(pattern, name)).IsEqualTo(expected);
    }

    [Test]
    public async Task APatternDerivedFromANameThatStartsWithAVersionMatchesTheNextVersion()
    {
        var pattern = _selector.DerivePattern("1.2.zip");

        await Assert.That(_selector.Matches(pattern, "1.3.zip")).IsTrue();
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
        await Assert.That(_selector.IsArchive(name)).IsEqualTo(expected);
    }
}