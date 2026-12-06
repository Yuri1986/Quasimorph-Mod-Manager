using QMM.Platform.Windows.AppData.Services;
using QMM.Tests.Common.Host.Services;

namespace QMM.Tests.Unit.AppData.WhenResolvingAppDataRoot;

// The rule only combines values from ISystemEnvironment, so it is checked on every OS.
public class ForWindows
{
    private static readonly string Home = Path.Combine(Path.GetTempPath(), "qmm-unit", "home");

    [Test]
    public async Task IsQuasimorphModManagerUnderLocalAppData()
    {
        var localAppData = Path.Combine(Home, "AppData", "Local");
        var environment = new FakeSystemEnvironment()
            .WithFolder(Environment.SpecialFolder.LocalApplicationData, localAppData);

        var root = new WindowsAppDataLocation(environment).GetDefaultRoot();

        await Assert.That(root).IsEqualTo(Path.Combine(localAppData, "QuasimorphModManager"));
    }

    [Test]
    public async Task WithoutLocalAppData_Throws()
    {
        var location = new WindowsAppDataLocation(new FakeSystemEnvironment());

        await Assert.That(location.GetDefaultRoot).Throws<InvalidOperationException>();
    }
}