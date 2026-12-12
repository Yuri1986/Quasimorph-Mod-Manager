using QMM.App.Startup.Models;
using QMM.App.Startup.Services;

namespace QMM.Tests.Unit.Startup.WhenParsingStartupOptions;

public class ForInvalidArguments
{
    [Test]
    public async Task IgnoresUnknownArguments()
    {
        var options = new StartupOptionsParser().Parse(["--unknown"]);

        await Assert.That(options).IsEqualTo(StartupOptions.Default);
    }

    [Test]
    [Arguments("--app-data")]
    [Arguments("--github-api")]
    [Arguments("--update-feed")]
    [Arguments("--webview-debug-port")]
    public async Task IgnoresAValueSwitchWithoutAValue(string valueSwitch)
    {
        var options = new StartupOptionsParser().Parse(["--unknown", valueSwitch]);

        await Assert.That(options).IsEqualTo(StartupOptions.Default);
    }
}