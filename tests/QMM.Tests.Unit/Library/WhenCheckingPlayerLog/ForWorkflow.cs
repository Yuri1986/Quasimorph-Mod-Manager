using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.App.Dialogs.Models;
using QMM.App.Library.Services;
using QMM.App.Library.ViewModels;
using QMM.App.Operations.Models;
using QMM.App.Shell.Abstractions;
using QMM.Core.LoadFailures.Models;
using QMM.Core.Operations.Abstractions;
using QMM.Core.Operations.Models;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Library.WhenCheckingPlayerLog;

/// <summary>
/// The Player.log workflow on its own: a scan reads it quietly, "Check Player.log" guards, reports errors, hands the
/// report over and then shows the dialog.
/// </summary>
public class ForWorkflow
{
    private static readonly DateTimeOffset LoggedAt = new(2026, 11, 29, 14, 2, 0, TimeSpan.Zero);

    private readonly MainWindowViewModelBuilder _builder = new();
    private readonly List<PlayerLogReport?> _shown = [];

    private static PlayerLogReport Report() => new(LoggedAt, [new ModLoadFailure("MCM", "Could not load MCM")]);

    [Test]
    public async Task AScan_ReadsItWhenThePanelsSettingsAreValid()
    {
        var report = Report();
        _builder.PlayerLog.Report = report;

        var read = await _builder.BuildPlayerLogCheck().ReadQuietlyAsync();

        await Assert.That(read).IsSameReferenceAs(report);
        await Assert.That(_builder.Dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task AScan_SkipsItWhenThePanelsSettingsAreInvalid()
    {
        var preflight = Substitute.For<IOperationPreflight>();
        preflight.CheckAsync(Operation.LoadFailurePanel, Arg.Any<CancellationToken>()).Returns(new OperationCheckResult(
            new OperationRequirements(Operation.LoadFailurePanel, "show load failures", [SettingKey.GameDataFolder], false),
            [new SettingValidationResult(SettingKey.GameDataFolder, false, "Game data folder: not set", null)],
            null));
        _builder.PlayerLog.Report = Report();
        var workflow = new PlayerLogCheckWorkflow(
            _builder.Guard,
            preflight,
            _builder.PlayerLog,
            _builder.Dialogs,
            Substitute.For<ILogFileOpener>(),
            MainWindowViewModelBuilder.BuildFormatter(),
            _builder.AppDataLocation,
            NullLogger<PlayerLogCheckWorkflow>.Instance);

        var read = await workflow.ReadQuietlyAsync();

        await Assert.That(read).IsNull();
        await Assert.That(_builder.PlayerLog.ReadCount).IsEqualTo(0);
    }

    [Test]
    public async Task AScan_IgnoresAnUnreadableFile()
    {
        _builder.PlayerLog.Failure = new IOException("locked");

        var read = await _builder.BuildPlayerLogCheck().ReadQuietlyAsync();

        await Assert.That(read).IsNull();
        await Assert.That(_builder.Dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task TheCheck_StopsWhenTheGuardRefuses()
    {
        _builder.Guard.Decision = GuardDecision.Refused;

        var folder = await _builder.BuildPlayerLogCheck().CheckAsync([], _shown.Add);

        await Assert.That(folder).IsNull();
        await Assert.That(_builder.Guard.Requests).IsEquivalentTo([Operation.LoadFailurePanel]);
        await Assert.That(_builder.PlayerLog.ReadCount).IsEqualTo(0);
        await Assert.That(_shown).IsEmpty();
    }

    [Test]
    public async Task TheCheck_ReportsAnUnreadableFile()
    {
        _builder.PlayerLog.Failure = new IOException("locked");

        var folder = await _builder.BuildPlayerLogCheck().CheckAsync([], _shown.Add);

        await Assert.That(folder).IsNull();
        await Assert.That(_shown).IsEmpty();
        var dialog = _builder.Dialogs.Shown.Single();
        await Assert.That(dialog.Kind).IsEqualTo(DialogKind.Error);
        await Assert.That(dialog.Title).IsEqualTo("Can't read Player.log");
    }

    [Test]
    public async Task TheCheck_WithoutAPlayerLog_ShowsThatAndSaysSo()
    {
        var folder = await _builder.BuildPlayerLogCheck().CheckAsync([], _shown.Add);

        await Assert.That(folder).IsNull();
        await Assert.That(_shown).IsEquivalentTo(new PlayerLogReport?[] { null });
        await Assert.That(_builder.Dialogs.Shown.Single().Message).StartsWith("The game data folder has no Player.log yet.");
    }

    [Test]
    public async Task TheCheck_ShowsTheReportFirst_ThenReturnsTheDialogsChoice()
    {
        var report = Report();
        _builder.PlayerLog.Report = report;
        _builder.Dialogs.Answer("MCM");
        var dialogsWhenShown = -1;

        var folder = await _builder.BuildPlayerLogCheck().CheckAsync([], shown =>
        {
            _shown.Add(shown);
            dialogsWhenShown = _builder.Dialogs.Shown.Count;
        });

        await Assert.That(folder).IsEqualTo("MCM");
        await Assert.That(_shown.Single()).IsSameReferenceAs(report);
        await Assert.That(dialogsWhenShown).IsEqualTo(0);
        await Assert.That(_builder.Dialogs.Shown.Single().ViewModel).IsTypeOf<PlayerLogCheckViewModel>();
    }
}