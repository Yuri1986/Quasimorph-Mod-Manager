using QMM.Core.DesktopIntegration.Models;
using QMM.Core.DesktopIntegration.Services;

namespace QMM.Tests.Unit.DesktopIntegration.WhenFormattingDesktopEntry;

public class ForExecutablePath
{
    private readonly DesktopEntryFormatter _formatter = new();

    [Test]
    public async Task APlainPathIsQuoted()
    {
        await Assert.That(_formatter.QuoteExec("/opt/apps/QMM.AppImage")).IsEqualTo("\"/opt/apps/QMM.AppImage\"");
    }

    [Test]
    public async Task SpacesStayInsideTheQuotes()
    {
        await Assert.That(_formatter.QuoteExec("/home/u/My Apps/QMM.AppImage"))
            .IsEqualTo("\"/home/u/My Apps/QMM.AppImage\"");
    }

    [Test]
    [Arguments("/a\"b", "\"/a\\\\\"b\"")]
    [Arguments("/a$b", "\"/a\\\\$b\"")]
    [Arguments("/a`b", "\"/a\\\\`b\"")]
    [Arguments("/a\\b", "\"/a\\\\\\\\b\"")]
    [Arguments("/100%/QMM", "\"/100%%/QMM\"")]
    public async Task ReservedCharactersAreEscapedTwice(string path, string expected)
    {
        await Assert.That(_formatter.QuoteExec(path)).IsEqualTo(expected);
    }

    [Test]
    public async Task TheEntryLaunchesTheQuotedPath_AndIsMarkedAsQmms()
    {
        var entry = _formatter.Format("/home/u/My Apps/QMM.AppImage", iconName: DesktopEntryNames.Id);

        await Assert.That(entry).StartsWith("[Desktop Entry]\nType=Application\n");
        await Assert.That(entry).Contains("Exec=\"/home/u/My Apps/QMM.AppImage\"\n");
        await Assert.That(entry).Contains("Icon=quasimorph-mod-manager\n");
        await Assert.That(entry).Contains("X-QMM-Managed=true\n");
        await Assert.That(entry).DoesNotContain("\r");
    }

    [Test]
    public async Task WithoutAnIcon_TheEntryHasNoIconKey()
    {
        await Assert.That(_formatter.Format("/opt/QMM", iconName: null)).DoesNotContain("Icon=");
    }

    [Test]
    public async Task ReadExecReturnsTheValueWritten()
    {
        var entry = _formatter.Format("/home/u/My Apps/QMM.AppImage", iconName: null).Replace("\n", "\r\n", StringComparison.Ordinal);

        await Assert.That(_formatter.ReadExec(entry)).IsEqualTo(_formatter.QuoteExec("/home/u/My Apps/QMM.AppImage"));
        await Assert.That(_formatter.ReadExec("[Desktop Entry]\nName=X\n")).IsNull();
    }
}