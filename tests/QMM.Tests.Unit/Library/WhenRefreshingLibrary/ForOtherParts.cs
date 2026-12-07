using QMM.App.Library.Abstractions;
using QMM.App.Operations.Models;
using QMM.Core.Operations.Models;

namespace QMM.Tests.Unit.Library.WhenRefreshingLibrary;

/// <summary>
/// <see cref="ILibraryCommands.RefreshAsync" />, which the download queue and the import call after they installed
/// mods: the Refresh button's command, through the guard (the Scan operation).
/// </summary>
public class ForOtherParts : LibraryViewModelTestBase
{
    [Test]
    public async Task ScansThroughTheGuard()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        var scans = Builder.LibraryLoader.LoadCount;

        await ((ILibraryCommands)library).RefreshAsync();

        await Assert.That(Builder.LibraryLoader.LoadCount).IsEqualTo(scans + 1);
        await Assert.That(Builder.Guard.Requests[^1]).IsEqualTo(Operation.Scan);
    }

    [Test]
    public async Task ARefusedGuardScansNothing()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        var scans = Builder.LibraryLoader.LoadCount;
        Builder.Guard.Decision = GuardDecision.Refused;

        await ((ILibraryCommands)library).RefreshAsync();

        await Assert.That(Builder.LibraryLoader.LoadCount).IsEqualTo(scans);
    }

    [Test]
    public async Task RunsTheRefreshButtonsCommand()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        var answer = new TaskCompletionSource<GuardDecision>();
        Builder.Guard.PendingAnswer = answer;

        var refreshing = ((ILibraryCommands)library).RefreshAsync();
        var runningWhileGuarded = library.RefreshCommand.IsRunning;
        answer.SetResult(GuardDecision.Proceed);
        await refreshing;

        await Assert.That(runningWhileGuarded).IsTrue();
        await Assert.That(library.RefreshCommand.IsRunning).IsFalse();
    }
}