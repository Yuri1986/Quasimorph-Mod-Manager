using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using QMM.App.Shell.Services;
using QMM.Core.Shell.Exceptions;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Shell.WhenOpeningLogFile;

public class ForLogFileOpener
{
    private readonly RecordingShellLauncher _shell = new();
    private readonly FakeLogger<LogFileOpener> _logger = new();

    private LogFileOpener Opener() => new(_shell, _logger);

    [Test]
    public async Task OpensTheFile_AndReturnsNoError()
    {
        var error = await Opener().TryOpenAsync("Player.log");

        await Assert.That(error).IsNull();
        await Assert.That(_shell.Opened).IsEquivalentTo(["Player.log"]);
        await Assert.That(_logger.Collector.Count).IsEqualTo(0);
    }

    [Test]
    [Arguments("launch")]
    [Arguments("missing")]
    [Arguments("refused")]
    public async Task AFailure_ReturnsWhy_AndIsLoggedOnceAsAWarning(string kind)
    {
        _shell.Failure = kind switch
        {
            "launch" => new ShellLaunchException("No editor."),
            "missing" => new FileNotFoundException("No editor."),
            _ => new ArgumentException("No editor."),
        };

        var error = await Opener().TryOpenAsync("Player.log");

        await Assert.That(error).IsEqualTo("No editor.");
        await Assert.That(_logger.Collector.Count).IsEqualTo(1);
        await Assert.That(_logger.LatestRecord.Level).IsEqualTo(LogLevel.Warning);
    }
}