using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Library.WhenScanningAtStartup;

public class ForSettings : LibraryViewModelTestBase
{
    [Test]
    public async Task WithValidSettings_TheLibraryIsScannedWithoutAskingTheGuard()
    {
        var library = Builder.UseLibrary(Fixture.ExistingInstall()).BuildLibrary();

        await library.LoadOnStartupAsync();

        await Assert.That(library.Mods.Count).IsEqualTo(5);
        await Assert.That(Builder.Guard.Requests).IsEmpty();
    }
}