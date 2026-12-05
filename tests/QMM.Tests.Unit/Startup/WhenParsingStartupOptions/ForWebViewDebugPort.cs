using QMM.App.Startup.Models;
using QMM.App.Startup.Services;

namespace QMM.Tests.Unit.Startup.WhenParsingStartupOptions;

public class ForWebViewDebugPort
{
    [Test]
    public async Task ReadsThePortAfterTheSwitch()
    {
        var options = new StartupOptionsParser().Parse(["--webview-debug-port", "9222", "--exit-after-startup"]);

        await Assert.That(options.WebViewDebugPort).IsEqualTo(9222);
        await Assert.That(options.ExitAfterStartup).IsTrue();
    }

    [Test]
    [Arguments("0")]
    [Arguments("65536")]
    [Arguments("-1")]
    [Arguments("port")]
    public async Task IgnoresAValueThatIsNoPort(string value)
    {
        var options = new StartupOptionsParser().Parse(["--webview-debug-port", value]);

        await Assert.That(options).IsEqualTo(StartupOptions.Default);
    }

    [Test]
    public async Task IgnoresTheSwitchWithoutAValue()
    {
        var options = new StartupOptionsParser().Parse(["--webview-debug-port"]);

        await Assert.That(options).IsEqualTo(StartupOptions.Default);
    }
}