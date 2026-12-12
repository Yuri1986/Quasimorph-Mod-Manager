using QMM.App.Dialogs.Models;
using QMM.App.Operations.Models;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Library.WhenRefreshingLibrary;

public class ForRefusedOrFailedScan : LibraryViewModelTestBase
{
    [Test]
    public async Task ARefusedGuardScansNothing()
    {
        Builder.Guard.Decision = GuardDecision.Refused;
        var library = Builder.BuildLibrary();

        await library.RefreshCommand.ExecuteAsync(null);

        await Assert.That(Builder.LibraryLoader.LoadCount).IsEqualTo(0);
    }

    [Test]
    public async Task AFailedScanShowsAnErrorAndKeepsTheOldRows()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        Builder.LibraryLoader.Failure = new IOException("The device is not ready.");
        await library.RefreshCommand.ExecuteAsync(null);

        var dialog = Builder.Dialogs.Shown.Single();
        await Assert.That(dialog.Kind).IsEqualTo(DialogKind.Error);
        await Assert.That(dialog.Message).IsEqualTo("The device is not ready.");
        await Assert.That(library.Mods.Count).IsEqualTo(5);
        await Assert.That(library.IsScanning).IsFalse();
    }
}