using QMM.Core.GitHub.Services;

namespace QMM.Tests.Unit.GitHub.WhenMatchingAssetPattern;

public class ForAssetNames
{
    private readonly GitHubAssetSelector _selector = new();

    [Test]
    [Arguments("MyMod-*.zip", "MyMod-2.0.0.zip", true)]
    [Arguments("MyMod-*.zip", "mymod-2.0.0.ZIP", true)]
    [Arguments("MyMod-*.zip", "MyMod-.zip", false)]
    [Arguments("MyMod-*.zip", "MyMod-2.0.0.tar.gz", false)]
    [Arguments("MyMod-*.zip", "OtherMod-2.0.0.zip", false)]
    [Arguments("My.Mod-*.zip", "MyXMod-1.zip", false)]
    [Arguments("MyMod.zip", "MyMod.zip", true)]
    public async Task AWildcardStandsForOneOrMoreCharacters(string pattern, string name, bool expected)
    {
        await Assert.That(_selector.Matches(pattern, name)).IsEqualTo(expected);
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
