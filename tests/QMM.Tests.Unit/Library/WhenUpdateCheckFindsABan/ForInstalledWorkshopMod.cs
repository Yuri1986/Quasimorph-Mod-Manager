using QMM.Core.ModUpdates.Models;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Library.WhenUpdateCheckFindsABan;

/// <summary>
/// Issue #36: a Workshop mod that Steam banned carries a warning in the library.
/// </summary>
public class ForInstalledWorkshopMod : LibraryViewModelTestBase
{
    private const string Folder = "3348894966 Double Backpack Size";

    [Test]
    public async Task TheRowShowsBannedOnWorkshop_AndAWarningWithSteamsReason()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        var before = library.WarningCount;

        Builder.UpdateStatuses.Apply(LibraryFixture.UpdateCheckFound(Folder, new RemoteModVersion(RemoteModVersionKind.Banned, BanReason: "Malware")));

        var row = library.Mods.Single(mod => mod.Folder == Folder);
        await Assert.That(row.StatusText).IsEqualTo("Banned on Workshop");
        await Assert.That(row.HasWarning).IsTrue();
        await Assert.That(row.Warning).StartsWith("Steam banned this Workshop item (Malware).");
        await Assert.That(library.WarningCount).IsEqualTo(before + 1);
    }

    [Test]
    public async Task ALaterCheckWithoutTheBan_ClearsTheWarning()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        Builder.UpdateStatuses.Apply(LibraryFixture.UpdateCheckFound(Folder, new RemoteModVersion(RemoteModVersionKind.Banned)));

        Builder.UpdateStatuses.Apply(LibraryFixture.UpdateCheckFound(Folder, new RemoteModVersion(RemoteModVersionKind.Available, DateTimeOffset.UnixEpoch)));

        var row = library.Mods.Single(mod => mod.Folder == Folder);
        await Assert.That(row.HasWarning).IsFalse();
        await Assert.That(row.StatusText).IsNotEqualTo("Banned on Workshop");
    }
}