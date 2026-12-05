using QMM.App.Library.ViewModels;
using QMM.Core.LoadFailures.Models;
using QMM.Core.Shell.Exceptions;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Library.WhenCheckingPlayerLog;

public class ForDialog : LibraryViewModelTestBase
{
    private static readonly DateTimeOffset LoggedAt = new(2026, 11, 29, 14, 2, 0, TimeSpan.Zero);
    private static readonly string LogPath = Path.Combine(Path.GetTempPath(), "qmm-game-data", "Player.log");

    private readonly RecordingShellLauncher _shell = new();

    private async Task<PlayerLogCheckViewModel> Dialog(params ModLoadFailure[] failures)
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        return new PlayerLogCheckViewModel(new PlayerLogReport(LoggedAt, failures, LogPath), library.Mods, _shell);
    }

    [Test]
    public async Task ListsEachFailureWithTheModsTitleAndReason()
    {
        var dialog = await Dialog(new ModLoadFailure("mcm", "Could not load MCM"), new ModLoadFailure("Gone", "missing"));

        await Assert.That(dialog.Heading).IsEqualTo("2 mods failed to load at the last game start");
        await Assert.That(dialog.Failures.Select(failure => (failure.Folder, failure.Reason)))
            .IsEquivalentTo([("MCM", "Could not load MCM"), ("Gone", "missing")]);
        await Assert.That(dialog.Failures[1].Title).IsEqualTo("Gone");
        await Assert.That(dialog.Failures[1].Hint).IsEqualTo(PlayerLogCheckViewModel.NotInstalledHint);
        await Assert.That(dialog.Failures[0].ShowCommand.CanExecute(null)).IsTrue();
        await Assert.That(dialog.Failures[1].ShowCommand.CanExecute(null)).IsFalse();
        await Assert.That(dialog.HasNoFailures).IsFalse();
    }

    [Test]
    public async Task TheHintIsTheModsOtherProblems()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        var mcm = Row(library, "MCM");
        var dialog = new PlayerLogCheckViewModel(
            new PlayerLogReport(LoggedAt, [new ModLoadFailure("MCM", "x")], LogPath), library.Mods, _shell);

        await Assert.That(dialog.Failures.Single().Hint).IsEqualTo(mcm.Problems ?? PlayerLogCheckViewModel.DefaultHint);
        await Assert.That(mcm.Problems).IsNotNull();
    }

    [Test]
    public async Task SaysWhenTheLogWasWritten()
    {
        var dialog = await Dialog(new ModLoadFailure("MCM", "x"));

        var local = LoggedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture);
        await Assert.That(dialog.Heading).IsEqualTo("1 mod failed to load at the last game start");
        await Assert.That(dialog.Subtitle).StartsWith($"Player.log written at the last game start: {local}.");
    }

    [Test]
    public async Task OpenPlayerLogOpensTheFile()
    {
        var dialog = await Dialog();

        await dialog.OpenPlayerLogCommand.ExecuteAsync(null);

        await Assert.That(_shell.Opened).IsEquivalentTo([LogPath]);
        await Assert.That(dialog.HasOpenError).IsFalse();
    }

    [Test]
    public async Task OpenPlayerLogThatFailsSaysWhy()
    {
        _shell.Failure = new ShellLaunchException("No editor.");
        var dialog = await Dialog();

        await dialog.OpenPlayerLogCommand.ExecuteAsync(null);

        await Assert.That(dialog.OpenError).IsEqualTo("No editor.");
    }

    [Test]
    public async Task CloseGivesNoMod()
    {
        var dialog = await Dialog(new ModLoadFailure("MCM", "x"));

        dialog.CloseCommand.Execute(null);

        await Assert.That(dialog.Result).IsNull();
    }
}