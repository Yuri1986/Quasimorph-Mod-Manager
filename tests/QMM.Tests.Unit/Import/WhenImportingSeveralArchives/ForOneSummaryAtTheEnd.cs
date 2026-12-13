using NSubstitute;

using QMM.App.Dialogs.Models;
using QMM.App.Import.Services;
using QMM.App.Import.ViewModels;
using QMM.Core.Operations.Models;
using QMM.Tests.Common.Import.Services;

namespace QMM.Tests.Unit.Import.WhenImportingSeveralArchives;

/// <summary>
/// Spec "From archive": several picked archives install one after another, an archive that fails doesn't stop the
/// others, and one summary after the last names what each installed, which failed and why.
/// </summary>
public class ForOneSummaryAtTheEnd : ImportWorkflowTestBase
{
    [Test]
    public async Task AFailingArchive_DoesNotStopTheOthers_AndTheSummaryNamesEach()
    {
        var first = Import.WriteArchive("ShowHunger.zip", new TestArchive().Mod("ShowHunger", "NBKRedSpy_ShowHunger").ToZip());
        var broken = Import.WriteArchive("NotAMod.zip", new TestArchive().File("readme.txt", "hi").ToZip());
        var last = Import.WriteArchive("SortToTabs.tar.gz", new TestArchive().Mod("SortToTabs", "NBKRedSpy_SortToTabs").ToTarGz());

        var installed = await Workflow.ImportArchivesAsync([first, broken, last]);

        await Assert.That(installed).IsTrue();
        await Assert.That(FileSystem.Directory.Exists(ModPath("NBKRedSpy_ShowHunger"))).IsTrue();
        await Assert.That(FileSystem.Directory.Exists(ModPath("NBKRedSpy_SortToTabs"))).IsTrue();
        var summary = Dialogs.Shown.Single();
        await Assert.That(summary.Kind).IsEqualTo(DialogKind.Error);
        await Assert.That(summary.Title).IsEqualTo(ImportOutcomeReporter.SummaryTitle);
        await Assert.That(summary.Message).IsEqualTo(Lines(
            "Installed mods from 2 of 3:",
            "ShowHunger.zip: NBKRedSpy_ShowHunger",
            "SortToTabs.tar.gz: NBKRedSpy_SortToTabs",
            "",
            "Failed:",
            "NotAMod.zip: No modmanifest.json found in NotAMod.zip."));
        await Assert.That(Import.StagingLeftovers()).IsEmpty();
    }

    [Test]
    public async Task TheGuardAndTheTrustNotice_AskOnceForTheWholeSet()
    {
        var first = Import.WriteArchive("ModA.zip", new TestArchive().Mod("", "ModA").ToZip());
        var second = Import.WriteArchive("ModB.zip", new TestArchive().Mod("", "ModB").ToZip());

        await Workflow.ImportArchivesAsync([first, second]);

        await Assert.That(Guard.Requests).IsEquivalentTo([Operation.Install]);
        await TrustNotice.Received(1).AcknowledgeAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task TheSummary_WaitsUntilTheLastArchiveIsInstalled()
    {
        var broken = Import.WriteArchive("NotAMod.zip", new TestArchive().File("readme.txt", "hi").ToZip());
        var last = Import.WriteArchive("ModB.zip", new TestArchive().Mod("", "ModB").ToZip());
        var lastInstalledAtDialog = false;
        Dialogs.Showing = _ => lastInstalledAtDialog = FileSystem.Directory.Exists(ModPath("ModB"));

        await Workflow.ImportArchivesAsync([broken, last]);

        await Assert.That(Dialogs.Shown).Count().IsEqualTo(1);
        await Assert.That(lastInstalledAtDialog).IsTrue();
    }

    [Test]
    public async Task AllInstalled_SaysSo_AndListsEveryMod()
    {
        var first = Import.WriteArchive("ModA.zip", new TestArchive().Mod("", "ModA").ToZip());
        var second = Import.WriteArchive("Pack.zip", new TestArchive().Mod("ModB", "ModB").Mod("ModC", "ModC").ToZip());
        Dialogs.AnswerDialog<ModRootPickerViewModel>(picker =>
        {
            picker.InstallCommand.Execute(null);
            return picker.Result;
        });

        await Workflow.ImportArchivesAsync([first, second]);

        var summary = Dialogs.Shown[Dialogs.Shown.Count - 1];
        await Assert.That(summary.Kind).IsEqualTo(DialogKind.Information);
        await Assert.That(summary.Title).IsEqualTo(ImportOutcomeReporter.SummaryTitle);
        await Assert.That(summary.Message).IsEqualTo(Lines(
            "All mods installed from all 2 archives:",
            "ModA.zip: ModA",
            "Pack.zip: ModB, ModC"));
    }

    [Test]
    public async Task AModPackWithNoModChosen_IsListedAsNothingInstalled()
    {
        var first = Import.WriteArchive("ModA.zip", new TestArchive().Mod("", "ModA").ToZip());
        var pack = Import.WriteArchive("Pack.zip", new TestArchive().Mod("ModB", "ModB").Mod("ModC", "ModC").ToZip());

        await Workflow.ImportArchivesAsync([first, pack]);

        await Assert.That(Dialogs.Shown[Dialogs.Shown.Count - 1].Message).IsEqualTo(Lines(
            "Installed mods from 1 of 2:",
            "ModA.zip: ModA",
            "",
            "Nothing installed (no mod chosen, or cancelled):",
            "Pack.zip"));
        await Assert.That(Import.StagingLeftovers()).IsEmpty();
    }

    [Test]
    public async Task AllFailed_ShowsTheErrorTitle_AndReportsNothingInstalled()
    {
        var first = Import.WriteArchive("NotAMod.zip", new TestArchive().File("readme.txt", "hi").ToZip());
        var second = Import.WriteArchive("Notes.zip", new TestArchive().File("notes.txt", "hi").ToZip());

        var installed = await Workflow.ImportArchivesAsync([first, second]);

        await Assert.That(installed).IsFalse();
        var summary = Dialogs.Shown.Single();
        await Assert.That(summary.Title).IsEqualTo(ImportOutcomeReporter.ErrorTitle);
        await Assert.That(summary.Message).IsEqualTo(Lines(
            "Installed mods from 0 of 2.",
            "",
            "Failed:",
            "NotAMod.zip: No modmanifest.json found in NotAMod.zip.",
            "Notes.zip: No modmanifest.json found in Notes.zip."));
    }

    [Test]
    public async Task SeveralDroppedPaths_GetTheSameSummary()
    {
        var archive = Import.WriteArchive("ModA.zip", new TestArchive().Mod("", "ModA").ToZip());
        var text = Import.WriteArchive("readme.txt", [1]);

        await Workflow.ImportDroppedAsync([archive, text]);

        await Assert.That(FileSystem.Directory.Exists(ModPath("ModA"))).IsTrue();
        await Assert.That(Dialogs.Shown.Single().Message).IsEqualTo(Lines(
            "Installed mods from 1 of 2:",
            "ModA.zip: ModA",
            "",
            "Failed:",
            "readme.txt: readme.txt isn't a .zip, .tar.gz or .tgz archive."));
    }

    [Test]
    public async Task InstallerWarnings_FollowTheSummary()
    {
        Pipeline.Settings.CurrentValue.GameDataFolder = null;
        var first = Import.WriteArchive("ModA.zip", new TestArchive().Mod("", "ModA").ToZip());
        var second = Import.WriteArchive("ModB.zip", new TestArchive().Mod("", "ModB").ToZip());

        await Workflow.ImportArchivesAsync([first, second]);

        await Assert.That(Dialogs.Shown.Single().Message).Contains("isn't in the game's load order");
    }

    private static string Lines(params string[] lines) => string.Join(Environment.NewLine, lines);
}