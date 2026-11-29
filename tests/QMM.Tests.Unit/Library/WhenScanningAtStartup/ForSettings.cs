using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Library.WhenScanningAtStartup;

public class ForSettings
{
    private readonly MainWindowViewModelBuilder _builder = new();

    [Test]
    public async Task WithValidSettings_TheLibraryIsScannedWithoutAskingTheGuard()
    {
        _builder.LibraryLoader.Snapshot = new LibraryFixture().ExistingInstall();
        var library = _builder.BuildLibrary();

        await library.LoadOnStartupAsync();

        await Assert.That(library.Mods.Count).IsEqualTo(5);
        await Assert.That(_builder.Guard.Requests).IsEmpty();
    }

    [Test]
    public async Task WithInvalidModsFolder_NothingIsScannedAndNoDialogIsShown()
    {
        _builder.Preflight.InvalidModsFolder = true;
        var library = _builder.BuildLibrary();

        await library.LoadOnStartupAsync();

        await Assert.That(_builder.LibraryLoader.LoadCount).IsEqualTo(0);
        await Assert.That(_builder.Dialogs.Shown).IsEmpty();
        await Assert.That(library.HasNoMods).IsTrue();
    }
}