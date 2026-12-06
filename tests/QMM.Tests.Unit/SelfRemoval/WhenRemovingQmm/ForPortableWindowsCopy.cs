using Microsoft.Extensions.Logging.Abstractions;

using QMM.App.Dialogs.Models;
using QMM.App.SelfRemoval.Services;
using QMM.Core.SelfRemoval.Models;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Lifetime.Services;
using QMM.Tests.Common.SelfRemoval.Services;

namespace QMM.Tests.Unit.SelfRemoval.WhenRemovingQmm;

public class ForPortableWindowsCopy
{
    private readonly RecordingDialogService _dialogs = new();
    private readonly RecordingLifetime _lifetime = new();

    [Test]
    public async Task TheFoldersToDeleteAreNamed_AndNothingIsRemoved()
    {
        var removal = new FakeQmmRemoval
        {
            Options = new QmmRemovalOptions(QmmRemovalKind.NotInstalled, "D:\\Tools\\QMM", "C:\\Data\\QuasimorphModManager", null),
        };

        await new QmmRemovalWorkflow(removal, _dialogs, _lifetime, NullLogger<QmmRemovalWorkflow>.Instance).RunAsync();

        var shown = _dialogs.Shown.Single();
        await Assert.That(shown.Kind).IsEqualTo(DialogKind.Information);
        await Assert.That(shown.Message!).Contains("nothing to uninstall");
        await Assert.That(shown.Message!).Contains("D:\\Tools\\QMM");
        await Assert.That(shown.Message!).Contains("C:\\Data\\QuasimorphModManager");
        await Assert.That(removal.Requests).IsEmpty();
        await Assert.That(_lifetime.ShutdownCalls).IsEmpty();
    }

    [Test]
    public async Task WithACustomDataFolder_OnlyTheProgramFolderIsNamed()
    {
        var removal = new FakeQmmRemoval
        {
            Options = new QmmRemovalOptions(QmmRemovalKind.NotInstalled, "D:\\Tools\\QMM", null, null),
        };

        await new QmmRemovalWorkflow(removal, _dialogs, _lifetime, NullLogger<QmmRemovalWorkflow>.Instance).RunAsync();

        await Assert.That(_dialogs.Shown.Single().Message!).DoesNotContain("QMM's data");
    }
}