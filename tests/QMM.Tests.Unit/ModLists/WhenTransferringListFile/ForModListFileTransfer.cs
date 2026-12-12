using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.App.ModLists.Services;
using QMM.Core.Library.Services;
using QMM.Core.ModLists.Abstractions;
using QMM.Core.ModLists.Models;
using QMM.Tests.Common.Dialogs.Services;

namespace QMM.Tests.Unit.ModLists.WhenTransferringListFile;

public class ForModListFileTransfer
{
    private readonly IModListFiles _files = Substitute.For<IModListFiles>();
    private readonly ScriptedFilePicker _picker = new();
    private readonly RecordingDialogService _dialogs = new();

    private ModListFileTransfer Transfer() => new(_files, _picker, _dialogs, new FolderNameSanitizer(), NullLogger<ModListFileTransfer>.Instance);

    [Test]
    public async Task ACancelledImportReadsNothing()
    {
        var list = await Transfer().ImportAsync();

        await Assert.That(list).IsNull();
        await _files.DidNotReceiveWithAnyArgs().ImportAsync(default!);
    }

    [Test]
    public async Task ACancelledExportDoesntComposeTheList()
    {
        var composed = false;

        await Transfer().ExportAsync("List", () =>
        {
            composed = true;
            return new ModList("List", []);
        });

        await Assert.That(composed).IsFalse();
        await Assert.That(_dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task CharactersWindowsRejectsAreReplacedByUnderscores_InTheSuggestedFileName()
    {
        await Transfer().ExportAsync(" A: b/c? \t. ", () => new ModList("A", []));

        await Assert.That(_picker.SuggestedNames.Single()).IsEqualTo("A_ b_c_ _..json");
    }

    [Test]
    public async Task AnEmptyNameSuggestsTheDefaultFileName()
    {
        await Transfer().ExportAsync("  ", () => new ModList("  ", []));

        await Assert.That(_picker.SuggestedNames.Single()).IsEqualTo("Default.json");
    }
}