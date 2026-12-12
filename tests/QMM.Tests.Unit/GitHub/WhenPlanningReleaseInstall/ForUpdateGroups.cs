using QMM.Core.GitHub.Models;
using QMM.Core.GitHub.Services;
using QMM.Core.Import.Models;
using QMM.Core.Library.Models;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.GitHub.WhenPlanningReleaseInstall;

/// <summary>
/// Which mods of a release's package install, and into which folders.
/// </summary>
public class ForUpdateGroups
{
    private static readonly GitHubModSource Recorded = new("owner", "pack", "Pack-*.zip", "v2", FakeClock.DefaultStart, false);

    private readonly GitHubInstallPlanner _planner = new(new FixedAppDataLocation("root"));

    private static FoundModRoot Root(string? uniqueModName, string relativePath = "x") => new(
        Path.Combine("staging", relativePath),
        relativePath,
        uniqueModName is null
            ? ManifestReadResult.Missing
            : new ManifestReadResult(ManifestStatus.Valid, new ModManifest(uniqueModName, [], []), null));

    private static InstalledMod Mod(string folder, string? uniqueModName) => new(
        folder,
        Path.Combine("mods", folder),
        uniqueModName is null
            ? ManifestReadResult.Missing
            : new ManifestReadResult(ManifestStatus.Valid, new ModManifest(uniqueModName, [], []), null),
        new GitHubModSource("owner", "pack", "Old-*.zip", "v1", null, false),
        new ModStateEntry(folder, folder + " title", uniqueModName ?? folder, new ManualModSource(), null, FakeClock.DefaultStart),
        null);

    private static ImportPackage Package(params FoundModRoot[] roots) =>
        new("Pack-2.zip", "staging", roots, new ArchiveModSource("Pack-2.zip", null, FakeClock.DefaultStart));

    [Test]
    public async Task AFirstInstall_PlansEachPickedMod_WithTheRecordedSource_AndNoTitle()
    {
        var plan = _planner.PlanFirstInstall([Root("ModA"), Root(null, "folder/b")], Recorded, GitHubReleaseShape.ModPack);

        await Assert.That(plan.Select(mod => mod.Label)).IsEquivalentTo(["ModA", "folder/b"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(plan.All(mod => mod.Title is null && mod.Mod.Source == Recorded && mod.Mod.TrackedFolder is null)).IsTrue();
    }

    [Test]
    public async Task TheOnlyMod_GoesIntoItsOwnFolder_WhateverTheRootsName()
    {
        var planned = _planner.PlanOnlyMod(Mod("MyFolder", "OldName"), Root("NewName"), Recorded);

        await Assert.That(planned.Label).IsEqualTo("NewName");
        await Assert.That(planned.Title).IsEqualTo("MyFolder title");
        await Assert.That(planned.Mod.TrackedFolder).IsEqualTo("MyFolder");
        await Assert.That(planned.Mod.Shape).IsEqualTo(GitHubReleaseShape.SingleMod);
        await Assert.That(planned.Mod.Source).IsEqualTo(Recorded);
    }

    [Test]
    public async Task AGroup_MatchesByUniqueModName_KeepingEachModsOwnSource_WithTheReleasesTagAndPattern()
    {
        var plan = _planner.PlanGroup([Mod("FolderA", "ModA")], Package(Root("ModB", "b"), Root("ModA", "a")), Recorded);

        var planned = plan.Mods.Single();
        await Assert.That(planned.Label).IsEqualTo("ModA");
        await Assert.That(planned.Mod.SourceFolder).IsEqualTo(Path.Combine("staging", "a"));
        await Assert.That(planned.Mod.TrackedFolder).IsEqualTo("FolderA");
        await Assert.That(planned.Mod.Source.AssetPattern).IsEqualTo("Pack-*.zip");
        await Assert.That(planned.Mod.Source.Tag).IsEqualTo("v2");
        await Assert.That(planned.Mod.Source.PublishedAt).IsEqualTo(FakeClock.DefaultStart);
        await Assert.That(plan.LeftOut).IsEquivalentTo(["ModB"]);
        await Assert.That(plan.Errors).IsEmpty();
    }

    [Test]
    public async Task AGroup_NamesUnreadableAndMissingMods_AsErrors()
    {
        var plan = _planner.PlanGroup([Mod("Broken", null), Mod("Gone", "Gone")], Package(Root("ModA")), Recorded);

        await Assert.That(plan.Mods).IsEmpty();
        await Assert.That(plan.Errors).IsEquivalentTo(
            [
                "Broken title: " + GitHubInstallPlanner.UnreadableManifestReason,
                "Gone title: " + GitHubInstallPlanner.NoLongerInReleaseReason,
            ],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task ASecondCopyOfAMod_IsAttachedToTheFirstCopysPlan()
    {
        var second = Mod("FolderA2", "ModA");

        var plan = _planner.PlanGroup([Mod("FolderA", "ModA"), second], Package(Root("ModA")), Recorded);

        var planned = plan.Mods.Single();
        await Assert.That(planned.Mod.TrackedFolder).IsEqualTo("FolderA");
        await Assert.That(planned.OtherCopies).IsEquivalentTo([second]);
    }
}