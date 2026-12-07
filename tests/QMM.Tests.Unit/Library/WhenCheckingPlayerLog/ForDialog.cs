using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using QMM.App.Library.Services;
using QMM.App.Library.ViewModels;
using QMM.App.Shell.Services;
using QMM.Core.Library.Services;
using QMM.Core.LoadFailures.Models;
using QMM.Core.Shell.Exceptions;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Library.WhenCheckingPlayerLog;

public class ForDialog : LibraryViewModelTestBase
{
    private static readonly DateTimeOffset LoggedAt = new(2026, 11, 29, 14, 2, 0, TimeSpan.Zero);
    private static readonly string LogPath = Path.Combine(Path.GetTempPath(), "qmm-game-data", "Player.log");

    private static readonly TimeZoneInfo PlusTwo = TimeZoneInfo.CreateCustomTimeZone("QMM+2", TimeSpan.FromHours(2), "QMM+2", "QMM+2");

    private readonly RecordingShellLauncher _shell = new();
    private readonly FakeTimeProvider _time = new();

    public ForDialog()
    {
        _time.SetLocalTimeZone(PlusTwo);
    }

    // Windows' path comparison unless a test says otherwise; the rows' folders exist in the fake file system only once.
    private PlayerLogCheckViewModel Create(
        PlayerLogReport report,
        IReadOnlyList<ModRowViewModel> rows,
        StringComparison folderComparison = StringComparison.OrdinalIgnoreCase) => new(
        report,
        rows,
        new LogFileOpener(_shell, NullLogger<LogFileOpener>.Instance),
        new ModDisplayFormatter(new ModSourceDetector(), _time),
        folderComparison);

    private async Task<PlayerLogCheckViewModel> Dialog(params ModLoadFailure[] failures)
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        return Create(new PlayerLogReport(LoggedAt, failures, LogPath), library.Mods);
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
    public async Task WhereTheOsComparesPathsExactly_AFolderInAnotherCase_IsNotTheMod()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        var dialog = Create(
            new PlayerLogReport(LoggedAt, [new ModLoadFailure("mcm", "Could not load MCM")], LogPath),
            library.Mods,
            StringComparison.Ordinal);

        await Assert.That(dialog.Failures.Single().Hint).IsEqualTo(PlayerLogCheckViewModel.NotInstalledHint);
        await Assert.That(dialog.Failures.Single().ShowCommand.CanExecute(null)).IsFalse();
    }

    [Test]
    public async Task TheHintIsTheModsOtherProblems()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        var mcm = Row(library, "MCM");
        var dialog = Create(new PlayerLogReport(LoggedAt, [new ModLoadFailure("MCM", "x")], LogPath), library.Mods);

        await Assert.That(dialog.Failures.Single().Hint).IsEqualTo(mcm.Problems ?? PlayerLogCheckViewModel.DefaultHint);
        await Assert.That(mcm.Problems).IsNotNull();
    }

    [Test]
    public async Task SaysWhenTheLogWasWritten()
    {
        var dialog = await Dialog(new ModLoadFailure("MCM", "x"));

        await Assert.That(dialog.Heading).IsEqualTo("1 mod failed to load at the last game start");
        await Assert.That(dialog.Subtitle).StartsWith("Player.log written at the last game start: 2026-11-29 16:02.");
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
    public async Task OpenPlayerLogThatIsGoneSaysWhy()
    {
        _shell.Failure = new FileNotFoundException("The file is gone.");
        var dialog = await Dialog();

        await dialog.OpenPlayerLogCommand.ExecuteAsync(null);

        await Assert.That(dialog.OpenError).IsEqualTo("The file is gone.");
    }

    [Test]
    public async Task CloseGivesNoMod()
    {
        var dialog = await Dialog(new ModLoadFailure("MCM", "x"));

        dialog.CloseCommand.Execute(null);

        await Assert.That(dialog.Result).IsNull();
    }
}