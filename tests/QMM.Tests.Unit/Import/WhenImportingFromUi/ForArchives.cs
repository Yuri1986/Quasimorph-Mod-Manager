using NSubstitute;

using QMM.App.Import.Services;
using QMM.App.Import.ViewModels;
using QMM.App.Operations.Models;
using QMM.Core.Library.Models;
using QMM.Core.Operations.Models;
using QMM.Tests.Common.Import.Services;

namespace QMM.Tests.Unit.Import.WhenImportingFromUi;

/// <summary>
/// Spec "From archive" and acceptance tests 21, 22 and 24 through the workflow (dialogs recorded, not shown).
/// </summary>
public class ForArchives : ImportWorkflowTestBase
{
    [Test]
    public async Task OneMod_InstallsWithoutAsking_AndStagingIsDeleted()
    {
        var path = Import.WriteArchive("ShowHunger.zip", new TestArchive().Mod("ShowHunger", "NBKRedSpy_ShowHunger").ToZip());

        var installed = await Workflow.ImportArchivesAsync([path]);

        await Assert.That(installed).IsTrue();
        await Assert.That(Guard.Requests).IsEquivalentTo([Operation.Install]);
        await Assert.That(Dialogs.Shown).IsEmpty();
        await Assert.That(FileSystem.Directory.Exists(ModPath("NBKRedSpy_ShowHunger"))).IsTrue();
        await Assert.That((await Pipeline.StateStore.LoadAsync())["NBKRedSpy_ShowHunger"].Source).IsTypeOf<ArchiveModSource>();
        await Assert.That(Import.StagingLeftovers()).IsEmpty();
    }

    [Test]
    public async Task SeveralMods_AskWhichOnes_AndInstallTheSelected()
    {
        var path = Import.WriteArchive("Pack.zip", new TestArchive().Mod("ModA", "ModA").Mod("ModB", "ModB").Mod("ModC", "ModC").ToZip());
        Dialogs.AnswerDialog<ModRootPickerViewModel>(picker =>
        {
            picker.Choices.Single(choice => choice.Name == "ModB").IsSelected = false;
            picker.InstallCommand.Execute(null);
            return picker.Result;
        });

        var installed = await Workflow.ImportArchivesAsync([path]);

        await Assert.That(installed).IsTrue();
        var picker = (ModRootPickerViewModel)Dialogs.Shown.Single().ViewModel!;
        await Assert.That(picker.Choices.Select(choice => choice.Name)).IsEquivalentTo(["ModA", "ModB", "ModC"]);
        await Assert.That(FileSystem.Directory.EnumerateDirectories(Pipeline.ModsFolder).Select(path => FileSystem.Path.GetFileName(path)))
            .IsEquivalentTo(["ModA", "ModC"]);
        await Assert.That(Import.StagingLeftovers()).IsEmpty();
    }

    [Test]
    public async Task CancelledPicker_InstallsNothing_AndStagingIsDeleted()
    {
        var path = Import.WriteArchive("Pack.zip", new TestArchive().Mod("ModA", "ModA").Mod("ModB", "ModB").ToZip());

        var installed = await Workflow.ImportArchivesAsync([path]);

        await Assert.That(installed).IsFalse();
        await Assert.That(FileSystem.Directory.EnumerateDirectories(Pipeline.ModsFolder)).IsEmpty();
        await Assert.That(Import.StagingLeftovers()).IsEmpty();
    }

    [Test]
    public async Task NoManifest_ShowsTheClearError()
    {
        var path = Import.WriteArchive("NotAMod.zip", new TestArchive().File("readme.txt", "hi").ToZip());

        var installed = await Workflow.ImportArchivesAsync([path]);

        await Assert.That(installed).IsFalse();
        var error = Dialogs.Shown.Single();
        await Assert.That(error.Title).IsEqualTo(ImportOutcomeReporter.ErrorTitle);
        await Assert.That(error.Message).IsEqualTo("No modmanifest.json found in NotAMod.zip.");
        await Assert.That(Import.StagingLeftovers()).IsEmpty();
    }

    [Test]
    public async Task TheError_IsShownAfterTheImportStoppedBeingTracked()
    {
        var path = Import.WriteArchive("NotAMod.zip", new TestArchive().File("readme.txt", "hi").ToZip());
        var busyAtDialog = true;
        Dialogs.Showing = _ => busyAtDialog = Tracker.IsBusy;

        _ = await Workflow.ImportArchivesAsync([path]);

        await Assert.That(Dialogs.Shown).Count().IsEqualTo(1);
        await Assert.That(busyAtDialog).IsFalse();
    }

    [Test]
    public async Task RefusedGuard_DoesNothing()
    {
        Guard.Decision = GuardDecision.Refused;
        var path = Import.WriteArchive("ShowHunger.zip", new TestArchive().Mod("", "NBKRedSpy_ShowHunger").ToZip());

        var installed = await Workflow.ImportArchivesAsync([path]);

        await Assert.That(installed).IsFalse();
        await TrustNotice.DidNotReceive().AcknowledgeAsync(Arg.Any<CancellationToken>());
        await Assert.That(Import.StagingLeftovers()).IsEmpty();
    }

    [Test]
    public async Task DeclinedTrustNotice_DoesNothing()
    {
        TrustNotice.AcknowledgeAsync(Arg.Any<CancellationToken>()).Returns(false);
        var path = Import.WriteArchive("ShowHunger.zip", new TestArchive().Mod("", "NBKRedSpy_ShowHunger").ToZip());

        var installed = await Workflow.ImportArchivesAsync([path]);

        await Assert.That(installed).IsFalse();
        await Assert.That(FileSystem.Directory.EnumerateDirectories(Pipeline.ModsFolder)).IsEmpty();
        await Assert.That(Import.StagingLeftovers()).IsEmpty();
    }

    [Test]
    public async Task InstallerWarnings_AreShownInTheSummary()
    {
        Pipeline.Settings.CurrentValue.GameDataFolder = null;
        var path = Import.WriteArchive("ShowHunger.zip", new TestArchive().Mod("", "NBKRedSpy_ShowHunger").ToZip());

        await Workflow.ImportArchivesAsync([path]);

        var summary = Dialogs.Shown.Single();
        await Assert.That(summary.Title).IsEqualTo(ImportOutcomeReporter.SummaryTitle);
        await Assert.That(summary.Message).Contains("isn't in the game's load order");
    }
}