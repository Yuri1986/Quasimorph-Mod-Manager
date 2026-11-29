using QMM.App.Startup.Models;
using QMM.App.Startup.Services;

namespace QMM.Tests.Unit.Startup.WhenParsingStartupOptions;

public class ForNoArguments
{
    [Test]
    public async Task GivesTheDefaults()
    {
        var options = new StartupOptionsParser().Parse([]);

        await Assert.That(options).IsEqualTo(StartupOptions.Default);
    }
}