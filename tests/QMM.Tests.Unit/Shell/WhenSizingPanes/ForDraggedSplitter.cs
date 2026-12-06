using Microsoft.Extensions.Logging.Abstractions;

using QMM.App.Shell.ViewModels;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Unit.Shell.WhenSizingPanes;

/// <summary>
/// Spec "Library view", resizable panes: after a splitter drag the widths are saved as shares, so the proportions
/// survive a resize, a maximize and a restart.
/// </summary>
public class ForDraggedSplitter
{
    private readonly InMemorySettingsStore _settings = new();

    private PaneLayoutViewModel Panes() => new(_settings, NullLogger<PaneLayoutViewModel>.Instance);

    [Test]
    public async Task NewWidths_AreSavedAsShares()
    {
        var panes = Panes();

        await panes.RememberAsync(detailsWidth: 300, listsWidth: 900, inactiveWidth: 400, activeWidth: 400);

        await Assert.That(panes.DetailsShare).IsEqualTo(0.25);
        await Assert.That(panes.InactiveShare).IsEqualTo(0.5);
        await Assert.That(_settings.Current.PaneLayout).IsEqualTo(new PaneLayout { DetailsShare = 0.25, InactiveShare = 0.5 });
        await Assert.That(_settings.SaveCount).IsEqualTo(1);
    }

    [Test]
    public async Task OtherSettings_AreKept()
    {
        _settings.Current = new SettingsFile { GameFolder = "game", TrustNoticeAcknowledged = true };

        await Panes().RememberAsync(300, 900, 400, 400);

        await Assert.That(_settings.Current.GameFolder).IsEqualTo("game");
        await Assert.That(_settings.Current.TrustNoticeAcknowledged).IsTrue();
    }

    [Test]
    public async Task SameProportions_DoNotWriteTheFile()
    {
        var panes = Panes();
        await panes.RememberAsync(300, 900, 400, 400);

        // A maximized window with the same proportions, or a click on a splitter without moving it.
        await panes.RememberAsync(600, 1800, 800, 800);

        await Assert.That(_settings.SaveCount).IsEqualTo(1);
    }

    [Test]
    public async Task PaneNotLaidOut_KeepsItsShare()
    {
        var panes = Panes();

        await panes.RememberAsync(detailsWidth: 300, listsWidth: 900, inactiveWidth: 0, activeWidth: 0);

        await Assert.That(panes.DetailsShare).IsEqualTo(0.25);
        await Assert.That(panes.InactiveShare).IsEqualTo(PaneLayoutViewModel.DefaultInactiveShare);
    }

    [Test]
    public async Task FailedSave_KeepsTheSharesForThisRun()
    {
        _settings.Failure = new UnauthorizedAccessException("read-only");
        var panes = Panes();

        await panes.RememberAsync(300, 900, 300, 900);

        await Assert.That(panes.DetailsShare).IsEqualTo(0.25);
        await Assert.That(panes.InactiveShare).IsEqualTo(0.25);
    }
}