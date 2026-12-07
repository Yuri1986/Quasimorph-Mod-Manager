using Microsoft.Extensions.Logging.Abstractions;

using QMM.App.SelfRemoval.Services;
using QMM.App.SelfRemoval.ViewModels;
using QMM.Core.SelfRemoval.Exceptions;
using QMM.Core.SelfRemoval.Models;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Lifetime.Services;
using QMM.Tests.Common.SelfRemoval.Services;

namespace QMM.Tests.Unit.SelfRemoval.WhenRemovingQmm;

public class ForLinuxCopy
{
    private readonly FakeQmmRemoval _removal = new();
    private readonly RecordingDialogService _dialogs = new();
    private readonly RecordingLifetime _lifetime = new();

    [Test]
    public async Task TheAnswersAreApplied_ThenQmmSaysSoAndCloses()
    {
        _dialogs.AnswerDialog<RemoveQmmDialogViewModel>(dialog =>
        {
            dialog.DeleteData = true;
            dialog.RemoveCommand.Execute(null);
            return dialog.Result;
        });

        await Create().RunAsync();

        await Assert.That(_removal.Requests).IsEquivalentTo([new QmmRemovalRequest(DeleteData: true, DeleteAppImage: false)]);
        await Assert.That(_dialogs.Shown[1].Title).IsEqualTo("QMM has been removed");
        await Assert.That(_dialogs.Shown[1].Message!).Contains("so is its data");
        await Assert.That(_lifetime.ShutdownCalls).IsEquivalentTo([0]);
    }

    [Test]
    public async Task ForTheTarGz_TheFolderLeftToDeleteIsNamed()
    {
        _removal.Options = new QmmRemovalOptions(QmmRemovalKind.InApp, "/opt/qmm", "/home/u/.local/share/quasimorph-mod-manager", null);
        _dialogs.AnswerDialog<RemoveQmmDialogViewModel>(dialog =>
        {
            dialog.RemoveCommand.Execute(null);
            return dialog.Result;
        });

        await Create().RunAsync();

        await Assert.That(_dialogs.Shown[1].Message!).Contains("Delete its folder to finish: /opt/qmm");
    }

    [Test]
    public async Task CancellingRemovesNothing()
    {
        await Create().RunAsync();

        await Assert.That(_removal.Requests).IsEmpty();
        await Assert.That(_lifetime.ShutdownCalls).IsEmpty();
    }

    [Test]
    public async Task AFailureIsShown_AndQmmStaysOpen()
    {
        _removal.Failure = new UnauthorizedAccessException("Access to the path is denied.");
        _dialogs.AnswerDialog<RemoveQmmDialogViewModel>(dialog =>
        {
            dialog.RemoveCommand.Execute(null);
            return dialog.Result;
        });

        await Create().RunAsync();

        await Assert.That(_dialogs.Shown[1].Title).IsEqualTo("Can't remove QMM");
        await Assert.That(_lifetime.ShutdownCalls).IsEmpty();
    }

    [Test]
    public async Task APartialRemoval_SaysWhatRemains_AndQmmStillCloses()
    {
        _removal.Failure = new QmmRemovalIncompleteException(
            "QMM's desktop entries are gone, but not everything could be deleted (busy). Delete what remains yourself:\n<data folder>");
        _dialogs.AnswerDialog<RemoveQmmDialogViewModel>(dialog =>
        {
            dialog.DeleteData = true;
            dialog.RemoveCommand.Execute(null);
            return dialog.Result;
        });

        await Create().RunAsync();

        await Assert.That(_dialogs.Shown[1].Title).IsEqualTo("QMM was only partly removed");
        await Assert.That(_dialogs.Shown[1].Message!).Contains("Delete what remains yourself:\n<data folder>");
        await Assert.That(_lifetime.ShutdownCalls).IsEquivalentTo([0]);
    }

    private QmmRemovalWorkflow Create() =>
        new(_removal, _dialogs, _lifetime, NullLogger<QmmRemovalWorkflow>.Instance);
}