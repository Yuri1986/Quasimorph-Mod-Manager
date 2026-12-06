using QMM.App.SelfRemoval.ViewModels;
using QMM.Core.SelfRemoval.Models;

namespace QMM.Tests.Unit.SelfRemoval.WhenAnsweringRemovalDialog;

public class ForCheckBoxes
{
    private static readonly QmmRemovalOptions AppImage =
        new(QmmRemovalKind.InApp, "/home/u/Apps/QMM.AppImage", "/home/u/.local/share/quasimorph-mod-manager", "/home/u/Apps/QMM.AppImage");

    [Test]
    public async Task NothingExtraIsDeletedByDefault()
    {
        var dialog = new RemoveQmmDialogViewModel(AppImage);

        dialog.RemoveCommand.Execute(null);

        await Assert.That(dialog.Result).IsEqualTo(QmmRemovalRequest.KeepData);
        await Assert.That(dialog.CanDeleteData).IsTrue();
        await Assert.That(dialog.CanDeleteAppImage).IsTrue();
        await Assert.That(dialog.HasLeftOverFolder).IsFalse();
    }

    [Test]
    public async Task TickedBoxesAreInTheResult()
    {
        var dialog = new RemoveQmmDialogViewModel(AppImage) { DeleteData = true, DeleteAppImage = true };

        dialog.RemoveCommand.Execute(null);

        await Assert.That(dialog.Result).IsEqualTo(new QmmRemovalRequest(true, true));
    }

    [Test]
    public async Task WithoutADataFolderOrAppImage_TheirBoxesAreHidden_AndTheFolderIsNamed()
    {
        var dialog = new RemoveQmmDialogViewModel(new QmmRemovalOptions(QmmRemovalKind.InApp, "/opt/qmm", null, null))
        {
            DeleteData = true,
            DeleteAppImage = true,
        };

        dialog.RemoveCommand.Execute(null);

        await Assert.That(dialog.CanDeleteData).IsFalse();
        await Assert.That(dialog.CanDeleteAppImage).IsFalse();
        await Assert.That(dialog.LeftOverMessage).IsEqualTo("Afterwards, delete QMM's folder yourself: /opt/qmm");
        await Assert.That(dialog.Result).IsEqualTo(QmmRemovalRequest.KeepData);
    }

    [Test]
    public async Task CancelGivesNoResult()
    {
        var dialog = new RemoveQmmDialogViewModel(AppImage) { DeleteData = true };

        dialog.CancelCommand.Execute(null);

        await Assert.That(dialog.Result).IsNull();
    }
}