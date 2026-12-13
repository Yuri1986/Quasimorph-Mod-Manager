using NSubstitute;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Import.Services;
using QMM.App.Import.ViewModels;
using QMM.App.Library.Abstractions;

namespace QMM.Tests.Unit.Import.WhenImportingFromUi;

/// <summary>
/// The menu commands and the drop over the real workflow: the error a path that isn't a usable folder or archive
/// reports (review AF-B6).
/// </summary>
public class ForMissingOrUnknownPaths : ImportWorkflowTestBase
{
    private readonly IFilePickerService _pickers = Substitute.For<IFilePickerService>();

    [Test]
    public async Task AddFolder_OnAFolderDeletedBeforeTheImport_ReportsThatItDoesNotExist()
    {
        var folder = FileSystem.Path.Combine(Import.Root, "unpacked", "ShowHunger");
        _pickers.PickFolderAsync(Arg.Any<string>(), Arg.Any<string?>()).Returns(folder);

        await BuildViewModel().AddFolderCommand.ExecuteAsync(null);

        var error = Dialogs.Shown.Single();
        await Assert.That(error.Title).IsEqualTo(ImportOutcomeReporter.ErrorTitle);
        await Assert.That(error.Message).IsEqualTo($"{folder} doesn't exist.");
    }

    [Test]
    public async Task ADroppedFile_ThatIsNoArchive_ReportsThatItIsNoArchive()
    {
        var path = Import.WriteArchive("readme.txt", [1]);

        await BuildViewModel().ImportDroppedCommand.ExecuteAsync([path]);

        var error = Dialogs.Shown.Single();
        await Assert.That(error.Title).IsEqualTo(ImportOutcomeReporter.ErrorTitle);
        await Assert.That(error.Message).IsEqualTo("readme.txt isn't a .zip, .tar.gz or .tgz archive.");
    }

    [Test]
    public async Task ADroppedPath_ThatIsGone_ReportsThatItIsNoArchive()
    {
        var path = FileSystem.Path.Combine(Import.Root, "unpacked", "ShowHunger");

        await BuildViewModel().ImportDroppedCommand.ExecuteAsync([path]);

        var error = Dialogs.Shown.Single();
        await Assert.That(error.Title).IsEqualTo(ImportOutcomeReporter.ErrorTitle);
        await Assert.That(error.Message).IsEqualTo("ShowHunger isn't a .zip, .tar.gz or .tgz archive.");
    }

    private ModImportViewModel BuildViewModel() => new(Workflow, _pickers, Substitute.For<ILibraryCommands>());
}