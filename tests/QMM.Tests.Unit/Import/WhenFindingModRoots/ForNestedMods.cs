using QMM.Core.Import.Services;
using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.Import.WhenFindingModRoots;

/// <summary>
/// Spec "From archive", "Find mods inside".
/// </summary>
public class ForNestedMods
{
    private readonly FakeFileSystem _fileSystem = new();

    private string Top => _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "staging", "abc");

    private void Manifest(string relativeFolder, string uniqueModName, string fileName = "modmanifest.json")
    {
        var folder = _fileSystem.Path.Combine([Top, .. relativeFolder.Split('/', StringSplitOptions.RemoveEmptyEntries)]);
        _fileSystem.Directory.CreateDirectory(folder);
        _fileSystem.File.WriteAllText(_fileSystem.Path.Combine(folder, fileName), $$"""{ "UniqueModName": "{{uniqueModName}}" }""");
    }

    private Task<IReadOnlyList<Core.Import.Models.FoundModRoot>> Find() =>
        new ModRootFinder(
            _fileSystem,
            new ModManifestReader(_fileSystem, new CaseInsensitiveFileFinder(_fileSystem), new ModManifestParser())).FindAsync(Top);

    [Test]
    public async Task ManifestAtTheTop_IsTheOnlyRoot_AndNestedManifestsAreSkipped()
    {
        Manifest("", "Pack");
        Manifest("Bundled/Inner", "Inner");

        var roots = await Find();

        await Assert.That(roots.Select(root => root.RelativePath)).IsEquivalentTo(["."]);
        await Assert.That(roots[0].UniqueModName).IsEqualTo("Pack");
    }

    [Test]
    public async Task ModsAtAnyDepth_AreFound_InOrder()
    {
        Manifest("Pack/ModB", "ModB");
        Manifest("ModA", "ModA");
        Manifest("Pack/Deep/Deeper/ModC", "ModC");
        _fileSystem.Directory.CreateDirectory(_fileSystem.Path.Combine(Top, "Empty"));

        var roots = await Find();

        await Assert.That(roots.Select(root => root.RelativePath))
            .IsEquivalentTo(["ModA", "Pack/Deep/Deeper/ModC", "Pack/ModB"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(roots.Select(root => root.UniqueModName!)).IsEquivalentTo(["ModA", "ModC", "ModB"]);
    }

    [Test]
    public async Task ManifestName_MatchesCaseInsensitively()
    {
        Manifest("ModA", "ModA", "ModManifest.JSON");

        var roots = await Find();

        await Assert.That(roots.Single().UniqueModName).IsEqualTo("ModA");
    }

    [Test]
    public async Task InvalidManifest_IsReturnedWithItsError()
    {
        var folder = _fileSystem.Path.Combine(Top, "Broken");
        _fileSystem.Directory.CreateDirectory(folder);
        _fileSystem.File.WriteAllText(_fileSystem.Path.Combine(folder, "modmanifest.json"), "{ not json");

        var root = (await Find()).Single();

        await Assert.That(root.Manifest.Status).IsEqualTo(ManifestStatus.Invalid);
        await Assert.That(root.UniqueModName).IsNull();
        await Assert.That(root.Manifest.Error).IsNotNull();
    }

    [Test]
    public async Task NoManifest_FindsNothing()
    {
        _fileSystem.Directory.CreateDirectory(_fileSystem.Path.Combine(Top, "Docs"));
        _fileSystem.File.WriteAllText(_fileSystem.Path.Combine(Top, "Docs", "readme.txt"), "hi");

        await Assert.That(await Find()).IsEmpty();
    }

    [Test]
    public async Task AnUnreadableManifest_IsARootWithTheFindersOwnMessage()
    {
        Manifest("Locked", "Locked");
        _fileSystem.GetFile(_fileSystem.Path.Combine(Top, "Locked", "modmanifest.json")).AllowedFileShare = FileShare.None;

        var roots = await Find();

        await Assert.That(roots.Single().Manifest.Status).IsEqualTo(ManifestStatus.Invalid);
        await Assert.That(roots.Single().Manifest.Error).StartsWith("it couldn't be read: ");
    }
}