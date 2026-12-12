using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using QMM.App.Dialogs.Services;
using QMM.App.Library.Services;
using QMM.App.ModBackups.Services;
using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Core.ModBackups.Abstractions;
using QMM.Core.ModBackups.Exceptions;
using QMM.Core.Operations.Services;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Library.Services;

namespace QMM.Tests.Unit.ModBackups.WhenBackingUpFromUi;

/// <summary>
/// Spec "Mod backups": one mod is saved to a file the user picks, several to a folder the user picks under their
/// default names; mods without a manifest are left out, and failures are shown together at the end.
/// </summary>
public class ForOneAndSeveralMods
{
    private readonly LibraryFixture _fixture = new();
    private readonly ScriptedFilePicker _pickers = new();
    private readonly IModBackupWriter _writer = Substitute.For<IModBackupWriter>();
    private readonly IModBackupFileNamer _namer = Substitute.For<IModBackupFileNamer>();
    private readonly RecordingDialogService _dialogs = new();
    private readonly OperationTracker _tracker = new();
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "qmm-backups");

    public ForOneAndSeveralMods()
    {
        _namer.DefaultName(Arg.Any<InstalledMod>()).Returns(call => $"{call.Arg<InstalledMod>().Folder} backup.zip");
        _namer.FreePath(Arg.Any<string>(), Arg.Any<InstalledMod>())
            .Returns(call => Path.Combine(call.ArgAt<string>(0), $"{call.Arg<InstalledMod>().Folder} backup.zip"));
    }

    private ModBackupWorkflow Workflow() =>
        new(_pickers, _writer, _namer, _tracker, _dialogs, new BatchResultReporter(_dialogs), new ShortListFormatter(), new ModLabelFormatter(new ModSourceDetector()), NullLogger<ModBackupWorkflow>.Instance);

    [Test]
    public async Task OneMod_IsSavedWhereTheUserChooses_UnderItsDefaultName()
    {
        var mod = _fixture.Mod("ShowHunger", "NBKRedSpy_ShowHunger");
        var path = Path.Combine(_folder, "chosen.zip");
        _pickers.Answer(path);

        var written = await Workflow().BackUpAsync([mod]);

        await Assert.That(written).IsEqualTo(1);
        await Assert.That(_pickers.SuggestedNames).IsEquivalentTo(["ShowHunger backup.zip"]);
        await _writer.Received(1).WriteAsync(mod, path, Arg.Any<CancellationToken>());
        await Assert.That(_dialogs.Shown.Single().Title).IsEqualTo(ModBackupWorkflow.SummaryTitle);
        await Assert.That(_dialogs.Shown.Single().Message).Contains(path);
    }

    [Test]
    public async Task OneMod_IsNamedAsInTheLibrary()
    {
        // Named like the library and the removal dialogs: without a recorded title, the folder name without its
        // Workshop ID, not the UniqueModName.
        var mod = _fixture.Mod("3348894966 Double Backpack Size", "DoubleBackpackSize");
        var path = Path.Combine(_folder, "chosen.zip");
        _pickers.Answer(path);

        await Workflow().BackUpAsync([mod]);

        await Assert.That(_dialogs.Shown.Single().Message).IsEqualTo($"Saved the backup of Double Backpack Size to {path}.");
    }

    [Test]
    public async Task SeveralMods_AreNamedAsInTheLibrary_InTheFailures()
    {
        var a = _fixture.Mod("3348894966 Double Backpack Size", "DoubleBackpackSize");
        var b = _fixture.Mod("B", "ModB");
        _pickers.Answer(_folder);
        _writer.WriteAsync(a, Arg.Any<string>(), Arg.Any<CancellationToken>()).ThrowsAsync(new ModBackupException("Locked."));

        await Workflow().BackUpAsync([a, b]);

        await Assert.That(_dialogs.Shown.Single().Message).Contains("Double Backpack Size: Locked.");
    }

    [Test]
    public async Task ACancelledPicker_WritesNothing()
    {
        _pickers.Answer(null);

        var written = await Workflow().BackUpAsync([_fixture.Mod("ShowHunger", "NBKRedSpy_ShowHunger")]);

        await Assert.That(written).IsEqualTo(0);
        await _writer.DidNotReceiveWithAnyArgs().WriteAsync(default!, default!, default);
        await Assert.That(_dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task OneModThatFails_ShowsTheReason()
    {
        var mod = _fixture.Mod("ShowHunger", "NBKRedSpy_ShowHunger");
        _pickers.Answer(Path.Combine(_folder, "chosen.zip"));
        _writer.WriteAsync(mod, Arg.Any<string>(), Arg.Any<CancellationToken>()).ThrowsAsync(new ModBackupException("Disk full."));

        var written = await Workflow().BackUpAsync([mod]);

        await Assert.That(written).IsEqualTo(0);
        await Assert.That(_dialogs.Shown.Single().Title).IsEqualTo(ModBackupWorkflow.ErrorTitle);
        await Assert.That(_dialogs.Shown.Single().Message).IsEqualTo("Disk full.");
        await Assert.That(_tracker.IsBusy).IsFalse();
    }

    [Test]
    public async Task SeveralMods_GoToOneFolder_EachUnderItsDefaultName()
    {
        var a = _fixture.Mod("A", "ModA");
        var b = _fixture.Mod("B", "ModB");
        _pickers.Answer(_folder);

        var written = await Workflow().BackUpAsync([a, b]);

        await Assert.That(written).IsEqualTo(2);
        await _writer.Received(1).WriteAsync(a, Path.Combine(_folder, "A backup.zip"), Arg.Any<CancellationToken>());
        await _writer.Received(1).WriteAsync(b, Path.Combine(_folder, "B backup.zip"), Arg.Any<CancellationToken>());
        await Assert.That(_dialogs.Shown.Single().Message).IsEqualTo($"Backed up 2 mods to {_folder}.");
    }

    [Test]
    public async Task ModsWithoutManifest_AreLeftOut_AndNamed()
    {
        var a = _fixture.Mod("A", "ModA");
        _pickers.Answer(_folder);

        var written = await Workflow().BackUpAsync([a, _fixture.WithoutManifest("Loose files")]);

        await Assert.That(written).IsEqualTo(1);
        await _writer.ReceivedWithAnyArgs(1).WriteAsync(default!, default!, default);
        await Assert.That(_dialogs.Shown.Single().Message).Contains("Backed up 1 mod to");
        await Assert.That(_dialogs.Shown.Single().Message).Contains("• Loose files");
    }

    [Test]
    public async Task OnlyModsWithoutManifest_AskForNoFolder_AndSaySo()
    {
        var written = await Workflow().BackUpAsync([_fixture.WithoutManifest("Loose files")]);

        await Assert.That(written).IsEqualTo(0);
        await Assert.That(_pickers.SuggestedNames).IsEmpty();
        await Assert.That(_dialogs.Shown.Single().Title).IsEqualTo(ModBackupWorkflow.ErrorTitle);
        await Assert.That(_dialogs.Shown.Single().Message).Contains("• Loose files");
    }

    [Test]
    public async Task AFailure_DoesntStopTheOthers_AndIsReportedAtTheEnd()
    {
        var a = _fixture.Mod("A", "ModA");
        var b = _fixture.Mod("B", "ModB");
        _pickers.Answer(_folder);
        _writer.WriteAsync(a, Arg.Any<string>(), Arg.Any<CancellationToken>()).ThrowsAsync(new ModBackupException("Locked."));

        var written = await Workflow().BackUpAsync([a, b]);

        await Assert.That(written).IsEqualTo(1);
        await _writer.Received(1).WriteAsync(b, Arg.Any<string>(), Arg.Any<CancellationToken>());
        var report = _dialogs.Shown.Single();
        await Assert.That(report.Title).IsEqualTo(ModBackupWorkflow.SummaryTitle);
        await Assert.That(report.Message).Contains("Backed up 1 of 2 mods");
        await Assert.That(report.Message).Contains("A: Locked.");
    }
}