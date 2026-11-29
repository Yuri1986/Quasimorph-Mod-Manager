using QMM.Core.Library.Models;
using QMM.Core.Library.Services;

namespace QMM.Tests.Unit.Library.WhenParsingManifest;

public class ForInvalidManifest
{
    private readonly ModManifestParser _parser = new();

    [Test]
    [Arguments("")]
    [Arguments("{ \"UniqueModName\": ")]
    [Arguments("not json")]
    [Arguments("[\"UniqueModName\"]")]
    [Arguments("null")]
    [Arguments("{ }")]
    [Arguments("{ \"UniqueModName\": \"   \" }")]
    [Arguments("{ \"UniqueModName\": 42 }")]
    [Arguments("{ \"UniqueModName\": \"A\", \"Dependencies\": \"B\" }")]
    [Arguments("{ \"UniqueModName\": \"A\", \"Assemblies\": [1] }")]
    public async Task ItIsReportedAsInvalid_WithAReason(string json)
    {
        var result = _parser.Parse(json);

        await Assert.That(result.Status).IsEqualTo(ManifestStatus.Invalid);
        await Assert.That(result.Manifest).IsNull();
        await Assert.That(result.Error).IsNotNull().And.Contains("modmanifest.json");
    }
}