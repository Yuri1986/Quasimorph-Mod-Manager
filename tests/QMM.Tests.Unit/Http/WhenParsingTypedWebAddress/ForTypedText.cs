using QMM.Core.Http.Models;

namespace QMM.Tests.Unit.Http.WhenParsingTypedWebAddress;

/// <summary>
/// Typed addresses (the Workshop browser's address box, Add by ID or URL): text without a scheme is read as https.
/// </summary>
public class ForTypedText
{
    [Test]
    [Arguments("steamcommunity.com/app/2059170/workshop/", "https://steamcommunity.com/app/2059170/workshop/")]
    [Arguments("github.com/owner/repo", "https://github.com/owner/repo")]
    public async Task TextWithoutAScheme_GetsHttps(string text, string expected)
    {
        var parsed = WebAddress.TryParse(text, out var address);

        await Assert.That(parsed).IsTrue();
        await Assert.That(address.Uri.AbsoluteUri).IsEqualTo(expected);
    }

    [Test]
    [Arguments("http://example.com/", "http://example.com/")]
    [Arguments("ftp://example.com/file", "ftp://example.com/file")]
    [Arguments("HTTPS://steamcommunity.com/", "https://steamcommunity.com/")]
    public async Task TextWithAScheme_KeepsIt(string text, string expected)
    {
        var parsed = WebAddress.TryParse(text, out var address);

        await Assert.That(parsed).IsTrue();
        await Assert.That(address.Uri.AbsoluteUri).IsEqualTo(expected);
    }

    [Test]
    [Arguments("http://")]
    [Arguments("https://exa mple.com:port")]
    public async Task TextThatIsNoAddress_IsRefused(string text)
    {
        var parsed = WebAddress.TryParse(text, out _);

        await Assert.That(parsed).IsFalse();
    }
}