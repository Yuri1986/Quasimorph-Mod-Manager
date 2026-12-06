using Microsoft.Extensions.Logging.Abstractions;

using QMM.App.Dialogs.Models;
using QMM.App.SelfRemoval.Services;
using QMM.Core.SelfRemoval.Models;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Lifetime.Services;
using QMM.Tests.Common.SelfRemoval.Services;

namespace QMM.Tests.Unit.SelfRemoval.WhenRemovingQmm;

public class ForInstalledWindowsCopy
{
    private readonly FakeQmmRemoval _removal = new()
    {
        Options = new QmmRemovalOptions(QmmRemovalKind.Uninstaller, "C:\\QMM", "C:\\Data", null),
    };

    private readonly RecordingDialogService _dialogs = new();
    private readonly RecordingLifetime _lifetime = new();

    [Test]
    public async Task ConfirmingStartsTheUninstaller_AndClosesQmm()
    {
        _dialogs.Answer(true);

        await Create().RunAsync();

        await Assert.That(_dialogs.Shown.Single().Kind).IsEqualTo(DialogKind.Question);
        await Assert.That(_dialogs.Shown.Single().Message!).Contains("asks whether to delete QMM's data");
        await Assert.That(_removal.Requests).IsEquivalentTo([QmmRemovalRequest.KeepData]);
        await Assert.That(_lifetime.ShutdownCalls).IsEquivalentTo([0]);
    }

    [Test]
    public async Task CancellingDoesNothing()
    {
        _dialogs.Answer(false);

        await Create().RunAsync();

        await Assert.That(_removal.Requests).IsEmpty();
        await Assert.That(_lifetime.ShutdownCalls).IsEmpty();
    }

    [Test]
    public async Task AFailedStartIsShown_AndQmmStaysOpen()
    {
        _dialogs.Answer(true);
        _removal.Failure = new IOException("The file is missing.");

        await Create().RunAsync();

        await Assert.That(_dialogs.Shown[1].Title).IsEqualTo("Can't start the uninstaller");
        await Assert.That(_dialogs.Shown[1].Message!).Contains("The file is missing.");
        await Assert.That(_lifetime.ShutdownCalls).IsEmpty();
    }

    private QmmRemovalWorkflow Create() =>
        new(_removal, _dialogs, _lifetime, NullLogger<QmmRemovalWorkflow>.Instance);
}