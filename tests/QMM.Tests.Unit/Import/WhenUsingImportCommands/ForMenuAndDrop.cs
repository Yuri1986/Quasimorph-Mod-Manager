using NSubstitute;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.Import.ViewModels;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Import.WhenUsingImportCommands;

/// <summary>
/// Mods → Add from archive, Mods → Add folder, and dropping on the main window.
/// </summary>
public class ForMenuAndDrop
{
    private readonly MainWindowViewModelBuilder _builder = new();

    private ModImportViewModel Build() => _builder.BuildImport(_builder.BuildLibrary());

    [Test]
    public async Task AddFromArchive_ImportsThePickedFile_AndRescans()
    {
        var archive = _builder.FileSystem.Path.Combine(_builder.FileSystem.Path.GetTempPath(), "Pack.zip");
        _builder.FilePicker.Answer(archive);
        var import = Build();

        await import.AddFromArchiveCommand.ExecuteAsync(null);

        await Assert.That(_builder.ImportWorkflow.Requests).IsEquivalentTo([$"archive:{archive}"]);
        await Assert.That(_builder.LibraryLoader.LoadCount).IsEqualTo(1);
    }

    [Test]
    public async Task AddFromArchive_ImportsEveryPickedFile_InOneRun_AndRescansOnce()
    {
        var temp = _builder.FileSystem.Path.GetTempPath();
        string[] archives = [
            _builder.FileSystem.Path.Combine(temp, "ModA.zip"),
            _builder.FileSystem.Path.Combine(temp, "ModB.tar.gz"),
            _builder.FileSystem.Path.Combine(temp, "ModC.tgz")];
        _builder.FilePicker.AnswerFiles(archives);

        await Build().AddFromArchiveCommand.ExecuteAsync(null);

        await Assert.That(_builder.ImportWorkflow.Requests).IsEquivalentTo(
            [.. archives.Select(archive => $"archive:{archive}")], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(_builder.ImportWorkflow.Calls).IsEqualTo(1);
        await Assert.That(_builder.LibraryLoader.LoadCount).IsEqualTo(1);
    }

    [Test]
    public async Task AddFolder_ImportsThePickedFolder()
    {
        var folder = _builder.FileSystem.Path.Combine(_builder.FileSystem.Path.GetTempPath(), "ShowHunger");
        _builder.FileSystem.Directory.CreateDirectory(folder);
        _builder.FilePicker.Answer(folder);

        await Build().AddFolderCommand.ExecuteAsync(null);

        await Assert.That(_builder.ImportWorkflow.Requests).IsEquivalentTo([$"folder:{folder}"]);
    }

    [Test]
    public async Task AnOpenPicker_KeepsTheOtherImportCommandsDisabled()
    {
        var picked = new TaskCompletionSource<IReadOnlyList<string>>();
        var pickers = Substitute.For<IFilePickerService>();
        pickers.PickFilesAsync(Arg.Any<string>(), Arg.Any<IReadOnlyList<FilePickerFilter>>()).Returns(picked.Task);
        var import = new ModImportViewModel(_builder.ImportWorkflow, pickers, _builder.BuildLibrary());

        var running = import.AddFromArchiveCommand.ExecuteAsync(null);

        await Assert.That(import.IsBusy).IsTrue();
        await Assert.That(import.AddFolderCommand.CanExecute(null)).IsFalse();
        await Assert.That(import.ImportDroppedCommand.CanExecute(["dropped.zip"])).IsFalse();
        picked.SetResult([]);
        await running;
        await Assert.That(import.IsBusy).IsFalse();
        await Assert.That(import.AddFolderCommand.CanExecute(null)).IsTrue();
    }

    [Test]
    public async Task CancelledPicker_ImportsNothing()
    {
        await Build().AddFromArchiveCommand.ExecuteAsync(null);

        await Assert.That(_builder.ImportWorkflow.Requests).IsEmpty();
        await Assert.That(_builder.LibraryLoader.LoadCount).IsEqualTo(0);
    }

    [Test]
    public async Task DroppedFolderAndFile_AreImportedInOrder_ByTheWorkflowsDroppedPathImport()
    {
        var folder = _builder.FileSystem.Path.Combine(_builder.FileSystem.Path.GetTempPath(), "Unpacked");
        var archive = _builder.FileSystem.Path.Combine(_builder.FileSystem.Path.GetTempPath(), "Pack.tar.gz");

        await Build().ImportDroppedCommand.ExecuteAsync([folder, archive]);

        // Which is a folder is the workflow's question, asked off the UI thread (review AF-B6).
        await Assert.That(_builder.ImportWorkflow.Requests).IsEquivalentTo(
            [$"dropped:{folder}", $"dropped:{archive}"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(_builder.ImportWorkflow.Calls).IsEqualTo(1);
        await Assert.That(_builder.LibraryLoader.LoadCount).IsEqualTo(1);
    }

    [Test]
    public async Task NothingInstalled_DoesNotRescan()
    {
        _builder.ImportWorkflow.Result = false;

        await Build().ImportDroppedCommand.ExecuteAsync(["Pack.zip"]);

        await Assert.That(_builder.LibraryLoader.LoadCount).IsEqualTo(0);
    }
}