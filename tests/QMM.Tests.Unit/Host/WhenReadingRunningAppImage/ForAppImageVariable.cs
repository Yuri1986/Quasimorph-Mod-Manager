using QMM.Platform.Linux.Host.Services;
using QMM.Tests.Common.Host.Services;

namespace QMM.Tests.Unit.Host.WhenReadingRunningAppImage;

// The rule only checks a value from ISystemEnvironment, so it is checked on every OS.
public class ForAppImageVariable
{
    [Test]
    public async Task AnAbsolutePath_IsTheFile()
    {
        var file = Path.Combine(Path.GetTempPath(), "qmm-unit", "Apps", "QMM.AppImage");

        var appImage = new RunningAppImage(new FakeSystemEnvironment().WithVariable("APPIMAGE", file));

        await Assert.That(appImage.FilePath).IsEqualTo(file);
    }

    [Test]
    [Arguments("")]
    [Arguments("QMM.AppImage")]
    [Arguments("Apps/QMM.AppImage")]
    public async Task AnEmptyOrRelativeValue_IsIgnored(string value)
    {
        var appImage = new RunningAppImage(new FakeSystemEnvironment().WithVariable("APPIMAGE", value));

        await Assert.That(appImage.FilePath).IsNull();
    }

    [Test]
    public async Task WithoutTheVariable_ThereIsNoFile()
    {
        var appImage = new RunningAppImage(new FakeSystemEnvironment());

        await Assert.That(appImage.FilePath).IsNull();
    }
}