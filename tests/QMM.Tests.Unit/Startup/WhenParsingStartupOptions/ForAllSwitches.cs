using QMM.App.Startup.Models;
using QMM.App.Startup.Services;

namespace QMM.Tests.Unit.Startup.WhenParsingStartupOptions;

public class ForAllSwitches
{
    [Test]
    public async Task ParsesEachOne()
    {
        var appData = Path.Combine(Path.GetTempPath(), "qmm-app-data");

        var options = new StartupOptionsParser().Parse(["--version", "--app-data", appData, "--exit-after-startup"]);

        await Assert.That(options).IsEqualTo(new StartupOptions(true, appData, true));
    }
}