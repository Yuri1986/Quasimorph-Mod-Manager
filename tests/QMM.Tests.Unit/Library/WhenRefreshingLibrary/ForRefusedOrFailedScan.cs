using QMM.App.Dialogs.Models;
using QMM.App.Operations.Models;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Library.WhenRefreshingLibrary;

public class ForRefusedOrFailedScan
{
    private readonly MainWindowViewModelBuilder _builder = new();

    [Test]
    public async Task ARefusedGuardScansNothing()
    {
        _builder.Guard.Decision = GuardDecision.Refused;
        var library = _builder.BuildLibrary();

        await library.RefreshCommand.ExecuteAsync(null);

        await Assert.That(_builder.LibraryLoader.LoadCount).IsEqualTo(0);
    }

    [Test]
    public async Task AFailedScanShowsAnErrorAndKeepsTheOldRows()
    {
        _builder.LibraryLoader.Snapshot = new LibraryFixture().ExistingInstall();
        var library = _builder.BuildLibrary();
        await library.RefreshCommand.ExecuteAsync(null);

        _builder.LibraryLoader.Failure = new IOException("The device is not ready.");
        await library.RefreshCommand.ExecuteAsync(null);

        var dialog = _builder.Dialogs.Shown.Single();
        await Assert.That(dialog.Kind).IsEqualTo(DialogKind.Error);
        await Assert.That(dialog.Message).IsEqualTo("The device is not ready.");
        await Assert.That(library.Mods.Count).IsEqualTo(5);
        await Assert.That(library.IsScanning).IsFalse();
    }
}