using QMM.Core.GitHub.Models;
using QMM.Core.GitHub.Services;
using QMM.Tests.Common.Archives.Services;

namespace QMM.Tests.Unit.GitHub.WhenDerivingAssetPattern;

public class ForAssetNames
{
    private readonly GitHubAssetSelector _selector = new(new ArchiveExtractorBuilder().Build());

    [Test]
    [Arguments("MyMod-1.4.2.zip", "MyMod-*.zip")]
    [Arguments("QM_SortToTabs_v1.5.2.zip", "QM_SortToTabs_*.zip")]
    [Arguments("QM_SortToTabs.zip", "QM_SortToTabs.zip")]
    [Arguments("QM2Mod-2.0.tar.gz", "QM2Mod-*.tar.gz")]
    [Arguments("Mod-1.0.1+0.tgz", "Mod-*+*.tgz")]
    [Arguments("mod.1.2.zip", "mod.*.zip")]
    [Arguments("1.2.zip", "*.zip")]
    public async Task VersionNumbersBecomeAWildcard_AndTheExtensionStays(string name, string pattern)
    {
        var asset = new GitHubReleaseAsset(name, new Uri("https://example.invalid/" + Uri.EscapeDataString(name)));

        await Assert.That(_selector.ForAsset(asset).AssetChoice.ToString()).IsEqualTo(pattern);
    }
}