using QMM.Core.Versioning.Services;

namespace QMM.Tests.Unit.Versioning.WhenComparingVersions;

public class ForSemanticVersions
{
    private readonly SemanticVersionComparer _comparer = new();

    [Test]
    [Arguments("0.1.1", "0.1.0")]
    [Arguments("v0.1.1", "0.1.0")]
    [Arguments("1.0.0", "0.9.9")]
    [Arguments("1.10.0", "1.9.0")]
    [Arguments("1.0.0", "1.0.0-rc.1")]
    [Arguments("1.0.0-rc.1", "1.0.0-beta.11")]
    [Arguments("1.0.0-beta.11", "1.0.0-beta.2")]
    [Arguments("1.0.0-beta", "1.0.0-alpha.1")]
    [Arguments("1.0.0-alpha.beta", "1.0.0-alpha.1")]
    [Arguments("1.0.0-alpha.1", "1.0.0-alpha")]
    [Arguments("0.1.0", "0.0.0-dev")]
    [Arguments("0.0.1", "0.0.1-dryrun.12")]
    public async Task TheFirstIsHigher(string higher, string lower)
    {
        await Assert.That(_comparer.TryCompare(higher, lower, out var forward)).IsTrue();
        await Assert.That(_comparer.TryCompare(lower, higher, out var backward)).IsTrue();

        await Assert.That(forward).IsPositive();
        await Assert.That(backward).IsNegative();
    }

    [Test]
    [Arguments("1.2.3", "v1.2.3")]
    [Arguments("1.2.3+abc", "1.2.3+def")]
    [Arguments("V1.2.3-beta.1", "1.2.3-beta.1")]
    public async Task TagsAndBuildMetadata_AreIgnored(string left, string right)
    {
        await Assert.That(_comparer.TryCompare(left, right, out var result)).IsTrue();

        await Assert.That(result).IsEqualTo(0);
    }

    [Test]
    [Arguments("0.1.0-rc.1", true)]
    [Arguments("v0.1.0-rc.1", true)]
    [Arguments("0.0.0-dev", true)]
    [Arguments("0.1.0", false)]
    [Arguments("0.1.0+abc", false)]
    [Arguments("latest", false)]
    public async Task PreReleases_AreRecognised(string version, bool expected)
    {
        await Assert.That(_comparer.IsPreRelease(version)).IsEqualTo(expected);
    }

    [Test]
    [Arguments("latest")]
    [Arguments("1.2")]
    [Arguments("1.2.3.4")]
    [Arguments("1.x.3")]
    [Arguments("1.2.3-")]
    [Arguments("1.2.3-beta..1")]
    [Arguments("-1.2.3")]
    public async Task NonVersions_DontCompare(string text)
    {
        await Assert.That(_comparer.TryCompare(text, "1.0.0", out _)).IsFalse();
        await Assert.That(_comparer.TryCompare("1.0.0", text, out _)).IsFalse();
    }
}