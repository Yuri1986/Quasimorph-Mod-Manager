using QMM.Core.Library.Services;

namespace QMM.Tests.Unit.Library.WhenParsingManifest;

/// <summary>
/// The optional <c>Author</c> and <c>AuthorUrl</c> fields: read when they are text, ignored otherwise, and the address
/// only when it is a web address.
/// </summary>
public class ForAuthorFields
{
    private readonly ModManifestParser _parser = new();

    [Test]
    public async Task TheAuthorAndAWebAddress_AreRead()
    {
        var manifest = _parser.Parse("""
            { "UniqueModName": "A", "author": "  Someone ", "AuthorUrl": " https://example.com/someone " }
            """).Manifest!;

        await Assert.That(manifest.Author).IsEqualTo("Someone");
        await Assert.That(manifest.AuthorUrl).IsEqualTo(new Uri("https://example.com/someone"));
    }

    [Test]
    public async Task WithoutThem_BothAreMissing()
    {
        var manifest = _parser.Parse("""{ "UniqueModName": "A" }""").Manifest!;

        await Assert.That(manifest.Author).IsNull();
        await Assert.That(manifest.AuthorUrl).IsNull();
    }

    [Test]
    [Arguments("file:///etc/passwd")]
    [Arguments("C:/Windows/System32/calc.exe")]
    [Arguments("steam://run/2059170")]
    [Arguments("javascript:alert(1)")]
    [Arguments("example.com/someone")]
    [Arguments("")]
    public async Task AnAddressThatIsntOnTheWeb_IsDropped(string address)
    {
        var json = $$"""{ "UniqueModName": "A", "Author": "Someone", "AuthorUrl": "{{address}}" }""";

        var manifest = _parser.Parse(json).Manifest!;

        await Assert.That(manifest.Author).IsEqualTo("Someone");
        await Assert.That(manifest.AuthorUrl).IsNull();
    }

    [Test]
    public async Task FieldsThatArentText_DontMakeItInvalid_AndAreIgnored()
    {
        var result = _parser.Parse("""{ "UniqueModName": "A", "Author": { "name": "x" }, "AuthorUrl": 42 }""");

        await Assert.That(result.Manifest).IsNotNull();
        await Assert.That(result.Manifest!.Author).IsNull();
        await Assert.That(result.Manifest.AuthorUrl).IsNull();
    }
}