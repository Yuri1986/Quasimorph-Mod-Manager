using QMM.App.Dialogs.Models;
using QMM.App.Operations.Models;
using QMM.Core.Library.Models;
using QMM.Core.LoadFailures.Models;
using QMM.Core.Operations.Models;

namespace QMM.Tests.Unit.Library.WhenShowingLoadFailures;

/// <summary>
/// Spec "Load-failure panel": <c>Player.log</c> failures next to the mod, with the log's time; acceptance test 2.
/// </summary>
public class ForPlayerLog : LibraryViewModelTestBase
{
    private static readonly DateTimeOffset LoggedAt = new(2026, 11, 29, 14, 2, 0, TimeSpan.Zero);

    private static PlayerLogReport Report(params ModLoadFailure[] failures) => new(LoggedAt, failures);

    private static string LocalTime => LoggedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture);

    [Test]
    public async Task AScan_ShowsThemNextToTheMod_AndInTheProblems()
    {
        Builder.PlayerLog.Report = Report(new ModLoadFailure("blvcknwh1te_qm_mcm_ingamemenu", "Could not load MCM"));

        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        var row = Row(library, "blvcknwh1te_QM_MCM_IngameMenu");
        await Assert.That(row.HasLoadFailure).IsTrue();
        await Assert.That(row.LoadFailure).IsEqualTo($"Failed to load at the last game start ({LocalTime}): Could not load MCM");
        await Assert.That(Row(library, "MCM").HasLoadFailure).IsFalse();
        var problem = library.Problems.Single(item => item.Problem.Kind == ModProblemKind.LoadFailed);
        await Assert.That(problem.Problem.UniqueModName).IsEqualTo("blvcknwh1te_QM_MCM_IngameMenu");
        await Assert.That(problem.Text).Contains(LocalTime);
        await Assert.That(problem.Text).Contains("Could not load MCM");
        await Assert.That(Builder.Dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task AScanWithoutTheGameDataFolder_SkipsThemSilently()
    {
        Builder.Preflight.InvalidModsFolder = true;
        Builder.PlayerLog.Report = Report(new ModLoadFailure("MCM", "broken"));

        await RefreshedLibrary(Fixture.ExistingInstall());

        await Assert.That(Builder.PlayerLog.ReadCount).IsEqualTo(0);
        await Assert.That(Builder.Dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task AnUnreadableLog_DoesntStopTheScan()
    {
        Builder.PlayerLog.Failure = new IOException("locked");

        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        await Assert.That(library.Mods.Count).IsEqualTo(5);
        await Assert.That(Builder.Dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task CheckPlayerLog_ReadsItAgain()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        Builder.PlayerLog.Report = Report(new ModLoadFailure("MCM", "broken"));

        await library.CheckLoadFailuresCommand.ExecuteAsync(null);

        await Assert.That(Builder.Guard.Requests[^1]).IsEqualTo(Operation.LoadFailurePanel);
        await Assert.That(Row(library, "MCM").HasLoadFailure).IsTrue();
        await Assert.That(library.Problems.Count).IsEqualTo(2);
        await Assert.That(library.ProblemsHeader).IsEqualTo("Problems (2)");
    }

    [Test]
    public async Task CheckPlayerLog_SaysWhenThereIsNothing()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        Builder.PlayerLog.Report = Report();

        await library.CheckLoadFailuresCommand.ExecuteAsync(null);

        await Assert.That(Builder.Dialogs.Shown.Single().Message).Contains("no mods that failed to load");
    }

    [Test]
    public async Task CheckPlayerLog_SaysWhenThereIsNoLog()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        await library.CheckLoadFailuresCommand.ExecuteAsync(null);

        await Assert.That(Builder.Dialogs.Shown.Single().Message).Contains("no Player.log");
    }

    [Test]
    public async Task CheckPlayerLog_RefusedByTheGuard_ReadsNothing()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        var reads = Builder.PlayerLog.ReadCount;
        Builder.Guard.Decision = GuardDecision.Refused;

        await library.CheckLoadFailuresCommand.ExecuteAsync(null);

        await Assert.That(Builder.PlayerLog.ReadCount).IsEqualTo(reads);
        await Assert.That(Builder.Dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task CheckPlayerLog_ReportsAReadError()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        Builder.PlayerLog.Failure = new IOException("locked");

        await library.CheckLoadFailuresCommand.ExecuteAsync(null);

        await Assert.That(Builder.Dialogs.Shown.Single().Kind).IsEqualTo(DialogKind.Error);
    }

    [Test]
    public async Task FailuresSurviveALoadOrderChange()
    {
        Builder.PlayerLog.Report = Report(new ModLoadFailure("MCM", "broken"));
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        await Row(library, "ShowHunger").ToggleEnabledCommand.ExecuteAsync(null);

        await Assert.That(library.Problems.Any(item => item.Problem.Kind == ModProblemKind.LoadFailed)).IsTrue();
    }
}