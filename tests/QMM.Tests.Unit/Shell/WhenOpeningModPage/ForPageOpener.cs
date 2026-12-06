using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using QMM.App.Dialogs.Models;
using QMM.App.Shell.Services;
using QMM.Core.Shell.Exceptions;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Shell.WhenOpeningModPage;

public class ForPageOpener
{
    private static readonly Uri Page = new("https://steamcommunity.com/sharedfiles/filedetails/?id=3348894966");

    private readonly RecordingShellLauncher _shell = new();
    private readonly RecordingDialogService _dialogs = new();
    private readonly FakeLogger<PageOpener> _logger = new();

    private PageOpener Opener() => new(_shell, _dialogs, _logger);

    [Test]
    public async Task OpensThePage()
    {
        await Opener().OpenAsync(Page, "the mod's page");

        await Assert.That(_shell.Opened).IsEquivalentTo([Page.AbsoluteUri]);
        await Assert.That(_dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task AFailure_ShowsAnErrorNamingThePage()
    {
        _shell.Failure = new ShellLaunchException("no browser");

        await Opener().OpenAsync(Page, "the mod's page");

        var dialog = _dialogs.Shown.Single();
        await Assert.That(dialog.Kind).IsEqualTo(DialogKind.Error);
        await Assert.That(dialog.Title).IsEqualTo("Can't open the mod's page");
        await Assert.That(dialog.Message).IsEqualTo("no browser");
        await Assert.That(dialog.Buttons).IsEquivalentTo([DialogTexts.CloseButton]);
        await Assert.That(_logger.Collector.Count).IsEqualTo(1);
        await Assert.That(_logger.LatestRecord.Level).IsEqualTo(LogLevel.Warning);
    }

    [Test]
    public async Task TryOpen_OpensThePage_AndReturnsNoError()
    {
        var error = await Opener().TryOpenAsync(Page);

        await Assert.That(error).IsNull();
        await Assert.That(_shell.Opened).IsEquivalentTo([Page.AbsoluteUri]);
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task TryOpen_AFailure_ReturnsWhy_LogsOnce_AndShowsNoDialog(bool refused)
    {
        _shell.Failure = refused ? new ArgumentException("not a web address") : new ShellLaunchException("not a web address");

        var error = await Opener().TryOpenAsync(Page);

        await Assert.That(error).IsEqualTo("not a web address");
        await Assert.That(_dialogs.Shown).IsEmpty();
        await Assert.That(_logger.Collector.Count).IsEqualTo(1);
        await Assert.That(_logger.LatestRecord.Level).IsEqualTo(LogLevel.Warning);
    }
}