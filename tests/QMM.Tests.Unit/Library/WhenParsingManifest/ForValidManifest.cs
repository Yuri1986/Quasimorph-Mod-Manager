using QMM.Core.Library.Models;
using QMM.Core.Library.Services;

namespace QMM.Tests.Unit.Library.WhenParsingManifest;

public class ForValidManifest
{
    private readonly ModManifestParser _parser = new();

    [Test]
    public async Task EveryKnownFieldIsRead_AndUnknownOnesAreIgnored()
    {
        var result = _parser.Parse("""
            { "UniqueModName": "MagnumUpgradePlanner",
              "Assemblies": ["MagnumUpgradePlanner.dll"],
              "Dependencies": ["Crynano_ModConfigMenu"],
              "SteamTags": ["Utility", "1.0"],
              "RoomPresetNamespaceSlot": "0",
              "SomethingNew": { "nested": [1, 2] } }
            """);

        await Assert.That(result.Status).IsEqualTo(ManifestStatus.Valid);
        await Assert.That(result.Error).IsNull();
        await Assert.That(result.Manifest!.UniqueModName).IsEqualTo("MagnumUpgradePlanner");
        await Assert.That(result.Manifest.Assemblies).IsEquivalentTo(["MagnumUpgradePlanner.dll"]);
        await Assert.That(result.Manifest.Dependencies).IsEquivalentTo(["Crynano_ModConfigMenu"]);
    }

    [Test]
    public async Task UnusedFieldsWithUnexpectedTypes_DontMakeItInvalid()
    {
        var result = _parser.Parse("""{ "UniqueModName": "A", "SteamTags": "Utility", "RoomPresetNamespaceSlot": 0 }""");

        await Assert.That(result.Status).IsEqualTo(ManifestStatus.Valid);
    }

    [Test]
    public async Task FieldNamesMatchCaseInsensitively()
    {
        var result = _parser.Parse("""{ "uniquemodname": "A", "DEPENDENCIES": ["B"] }""");

        await Assert.That(result.Manifest!.UniqueModName).IsEqualTo("A");
        await Assert.That(result.Manifest.Dependencies).IsEquivalentTo(["B"]);
    }

    [Test]
    public async Task MissingLists_AreEmpty()
    {
        var result = _parser.Parse("""{ "UniqueModName": "A" }""");

        await Assert.That(result.Manifest!.Assemblies).IsEmpty();
        await Assert.That(result.Manifest.Dependencies).IsEmpty();
    }

    [Test]
    public async Task CommentsAndTrailingCommas_AreAccepted()
    {
        var result = _parser.Parse("""
            {
              // hand-written manifests often carry these
              "UniqueModName": "A",
              "Dependencies": ["B",],
            }
            """);

        await Assert.That(result.Status).IsEqualTo(ManifestStatus.Valid);
        await Assert.That(result.Manifest!.Dependencies).IsEquivalentTo(["B"]);
    }

    [Test]
    public async Task BlankAndNullEntries_AreDropped_AndNamesTrimmed()
    {
        var result = _parser.Parse("""{ "UniqueModName": "  A  ", "Dependencies": ["", null, " B ", "   "] }""");

        await Assert.That(result.Manifest!.UniqueModName).IsEqualTo("A");
        await Assert.That(result.Manifest.Dependencies).IsEquivalentTo(["B"]);
    }
}