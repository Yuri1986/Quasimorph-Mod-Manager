using QMM.Core.Versioning.Models;

namespace QMM.Tests.Unit.Versioning.WhenParsingVersions;

/// <summary>
/// The SemVer value type: what parses, its parts, and precedence order and equality.
/// </summary>
public class ForSemanticVersion
{
    [Test]
    [Arguments("1.2.3", 1UL, 2UL, 3UL, "")]
    [Arguments("v1.2.4-rc.1", 1UL, 2UL, 4UL, "rc.1")]
    [Arguments(" V0.0.1-dev.3+abc ", 0UL, 0UL, 1UL, "dev.3")]
    [Arguments("10.20.30-alpha-beta", 10UL, 20UL, 30UL, "alpha-beta")]
    public async Task AVersion_ParsesIntoItsParts(string text, ulong major, ulong minor, ulong patch, string preRelease)
    {
        var parsed = SemanticVersion.TryParse(text, out var version);

        await Assert.That(parsed).IsTrue();
        await Assert.That(version.Major).IsEqualTo(major);
        await Assert.That(version.Minor).IsEqualTo(minor);
        await Assert.That(version.Patch).IsEqualTo(patch);
        await Assert.That(string.Join('.', version.PreRelease)).IsEqualTo(preRelease);
        await Assert.That(version.IsPreRelease).IsEqualTo(preRelease.Length > 0);
    }

    [Test]
    [Arguments("latest")]
    [Arguments("1.2")]
    [Arguments("1.2.3.4")]
    [Arguments("1.2.x")]
    [Arguments("1.2.3-")]
    [Arguments("1.2.3-rc..1")]
    [Arguments("1.2.3-rc_1")]
    [Arguments("-1.2.3")]
    public async Task Text_ThatIsNotSemVer_DoesNotParse(string text)
    {
        await Assert.That(SemanticVersion.TryParse(text, out _)).IsFalse();
    }

    [Test]
    [Arguments("1.0.0-alpha", "1.0.0-alpha.1")]
    [Arguments("1.0.0-alpha.1", "1.0.0-alpha.beta")]
    [Arguments("1.0.0-alpha.beta", "1.0.0-beta")]
    [Arguments("1.0.0-beta.2", "1.0.0-beta.11")]
    [Arguments("1.0.0-rc.1", "1.0.0")]
    [Arguments("1.0.0", "1.0.1")]
    [Arguments("1.9.0", "1.10.0")]
    [Arguments("1.10.0", "2.0.0")]
    [Arguments("1.0.0-beta.11", "1.0.0-rc.1")]
    [Arguments("0.1.0", "v0.1.1")]
    [Arguments("0.0.0-dev", "0.1.0")]
    [Arguments("0.0.1-dryrun.12", "0.0.1")]
    public async Task Versions_OrderByPrecedence(string lower, string higher)
    {
        _ = SemanticVersion.TryParse(lower, out var low);
        _ = SemanticVersion.TryParse(higher, out var high);

        await Assert.That(low < high).IsTrue();
        await Assert.That(high.CompareTo(low)).IsEqualTo(1);
        await Assert.That(low.CompareTo(high)).IsEqualTo(-1);
    }

    [Test]
    public async Task BuildMetadataAndAPrefix_DoNotChangeEquality()
    {
        _ = SemanticVersion.TryParse("v1.0.0-rc.1+a", out var a);
        _ = SemanticVersion.TryParse("1.0.0-rc.1+b", out var b);

        await Assert.That(a == b).IsTrue();
        await Assert.That(a.GetHashCode()).IsEqualTo(b.GetHashCode());
        await Assert.That(a.ToString()).IsEqualTo("1.0.0-rc.1");
    }

    [Test]
    public async Task NumericPreReleaseIdentifiers_WithLeadingZeros_AreEqualAndHashAlike()
    {
        _ = SemanticVersion.TryParse("1.0.0-rc.1", out var a);
        _ = SemanticVersion.TryParse("1.0.0-rc.01", out var b);

        await Assert.That(a == b).IsTrue();
        await Assert.That(a.GetHashCode()).IsEqualTo(b.GetHashCode());
    }

    [Test]
    public async Task TheDefault_IsZeroWithoutPreRelease()
    {
        await Assert.That(default(SemanticVersion).ToString()).IsEqualTo("0.0.0");
        await Assert.That(default(SemanticVersion).PreRelease).IsEmpty();
    }
}