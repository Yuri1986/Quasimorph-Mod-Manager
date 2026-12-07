using QMM.Core.Installation.Services;
using QMM.Core.Library.Models;
using QMM.Tests.Common.AppData.Services;

namespace QMM.Tests.Unit.Installation.WhenCheckingDependencies;

/// <summary>
/// The dependencies of a mod being installed that nothing in the mods folder provides.
/// </summary>
public class ForInstalledMods
{
    private readonly ModDependencyChecker _checker = new(new FixedAppDataLocation("root"));

    private static ModManifest Manifest(string name, params string[] dependencies) => new(name, [], dependencies);

    private static InstalledMod Mod(string folder, string? uniqueModName) => new(
        folder,
        Path.Combine("mods", folder),
        uniqueModName is null
            ? ManifestReadResult.Missing
            : new ManifestReadResult(ManifestStatus.Valid, Manifest(uniqueModName), null),
        new ManualModSource(),
        null,
        null);

    [Test]
    public async Task ADependencyAnInstalledModProvides_IsNotMissing()
    {
        var missing = _checker.FindMissing(Manifest("Needy", "Base", "Other"), [Mod("BaseFolder", "Base")], []);

        await Assert.That(missing).IsEquivalentTo(["Other"]);
    }

    [Test]
    public async Task ADependencyOnlyAReplacedFolderProvided_IsMissing()
    {
        var missing = _checker.FindMissing(Manifest("Needy", "Base"), [Mod("BaseFolder", "Base")], ["BaseFolder"]);

        await Assert.That(missing).IsEquivalentTo(["Base"]);
    }

    [Test]
    public async Task TheModItself_AndAFolderWithoutAManifest_AreHandled_AndRepeatsAreListedOnce()
    {
        var missing = _checker.FindMissing(
            Manifest("Needy", "Needy", "Gone", "Gone"),
            [Mod("NoManifest", null)],
            []);

        await Assert.That(missing).IsEquivalentTo(["Gone"]);
    }

    [Test]
    public async Task UniqueModNames_AreComparedExactly()
    {
        var missing = _checker.FindMissing(Manifest("Needy", "base"), [Mod("BaseFolder", "Base")], []);

        await Assert.That(missing).IsEquivalentTo(["base"]);
    }

    [Test]
    public async Task ReplacedFolders_AreComparedTheWayTheOsComparesPaths()
    {
        var checker = new ModDependencyChecker(
            new FixedAppDataLocation("root") { PathComparison = StringComparison.OrdinalIgnoreCase });

        var missing = checker.FindMissing(Manifest("Needy", "Base"), [Mod("BaseFolder", "Base")], ["basefolder"]);

        await Assert.That(missing).IsEquivalentTo(["Base"]);
    }
}