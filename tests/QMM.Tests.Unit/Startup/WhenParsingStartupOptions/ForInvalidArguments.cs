using QMM.App.Startup.Models;
using QMM.App.Startup.Services;

namespace QMM.Tests.Unit.Startup.WhenParsingStartupOptions;

public class ForInvalidArguments
{
    [Test]
    public async Task IgnoresUnknownArguments_AndAppDataWithoutValue()
    {
        var options = new StartupOptionsParser().Parse(["--unknown", "--app-data"]);

        await Assert.That(options).IsEqualTo(StartupOptions.Default);
    }
}