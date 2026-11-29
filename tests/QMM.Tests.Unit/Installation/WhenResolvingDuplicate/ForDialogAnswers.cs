using QMM.App.Dialogs.ViewModels;
using QMM.App.Installation.Services;
using QMM.Core.Installation.Models;
using QMM.Tests.Common.Dialogs.Services;

namespace QMM.Tests.Unit.Installation.WhenResolvingDuplicate;

public class ForDialogAnswers
{
    private static readonly DuplicateConflict Conflict = new(
        "Crynano_ModConfigMenu", "Mod Configuration Menu", "3469678797 Mod Configuration Menu", ["MCM"]);

    [Test]
    [Arguments(DialogDuplicateResolver.ReplaceButton, DuplicateResolution.Replace)]
    [Arguments(DialogDuplicateResolver.KeepBothButton, DuplicateResolution.KeepBoth)]
    [Arguments(DialogDuplicateResolver.CancelButton, DuplicateResolution.Cancel)]
    [Arguments(null, DuplicateResolution.Cancel)]
    public async Task TheClickedButton_IsTheAnswer(string? clicked, DuplicateResolution expected)
    {
        var dialogs = new RecordingDialogService().Answer(clicked);

        var resolution = await new DialogDuplicateResolver(dialogs).ResolveAsync(Conflict);

        await Assert.That(resolution).IsEqualTo(expected);
    }

    [Test]
    public async Task TheDialog_NamesTheModAndTheOtherFolders()
    {
        var dialogs = new RecordingDialogService();

        await new DialogDuplicateResolver(dialogs).ResolveAsync(Conflict);

        var dialog = (MessageDialogViewModel)dialogs.Shown.Single().ViewModel!;
        await Assert.That(dialog.Message).Contains("Crynano_ModConfigMenu");
        await Assert.That(dialog.Message).Contains("• MCM");
        await Assert.That(dialog.Buttons.Select(button => button.Text))
            .IsEquivalentTo([DialogDuplicateResolver.ReplaceButton, DialogDuplicateResolver.KeepBothButton, DialogDuplicateResolver.CancelButton]);
    }
}