using QMM.Platform.MacOS.AppData.Services;
using QMM.Tests.Common.Host.Services;

namespace QMM.Tests.Unit.AppData.WhenResolvingAppDataRoot;

// The rule only combines values from ISystemEnvironment, so it is checked on every OS.
public class ForMacOS
{
    private static readonly string Home = Path.Combine(Path.GetTempPath(), "qmm-unit", "home");

    [Test]
    public async Task IsQmmUnderApplicationSupport()
    {
        var environment = new FakeSystemEnvironment().WithFolder(Environment.SpecialFolder.UserProfile, Home);

        var root = new MacOSAppDataLocation(environment).GetDefaultRoot();

        await Assert.That(root).IsEqualTo(Path.Combine(Home, "Library", "Application Support", "QMM"));
    }

    [Test]
    public async Task WithoutHome_Throws()
    {
        var location = new MacOSAppDataLocation(new FakeSystemEnvironment());

        await Assert.That(location.GetDefaultRoot).Throws<InvalidOperationException>();
    }
}