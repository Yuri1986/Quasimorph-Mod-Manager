using QMM.Core.ModUpdates.Models;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Library.WhenUpdateCheckFindsABan;

/// <summary>
/// Issue #36: a Workshop mod that Steam banned carries a warning in the library.
/// </summary>
public class ForInstalledWorkshopMod
{
    private const string Folder = "3348894966 Double Backpack Size";

    private readonly MainWindowViewModelBuilder _builder = new();

    [Test]
    public async Task TheRowShowsBannedOnWorkshop_AndAWarningWithSteamsReason()
    {
        _builder.LibraryLoader.Snapshot = new LibraryFixture().ExistingInstall();
        var library = _builder.BuildLibrary();
        await library.RefreshCommand.ExecuteAsync(null);
        var before = library.WarningCount;

        _builder.UpdateStatuses.Apply(new ModUpdateCheckResult(
            [],
            new Dictionary<string, RemoteModVersion>
            {
                [Folder] = new(RemoteModVersionKind.Banned, BanReason: "Malware"),
            },
            [], new HashSet<string>()));

        var row = library.Mods.Single(mod => mod.Folder == Folder);
        await Assert.That(row.StatusText).IsEqualTo("Banned on Workshop");
        await Assert.That(row.HasWarning).IsTrue();
        await Assert.That(row.Warning).StartsWith("Steam banned this Workshop item (Malware).");
        await Assert.That(library.WarningCount).IsEqualTo(before + 1);
    }

    [Test]
    public async Task ALaterCheckWithoutTheBan_ClearsTheWarning()
    {
        _builder.LibraryLoader.Snapshot = new LibraryFixture().ExistingInstall();
        var library = _builder.BuildLibrary();
        await library.RefreshCommand.ExecuteAsync(null);
        _builder.UpdateStatuses.Apply(new ModUpdateCheckResult(
            [], new Dictionary<string, RemoteModVersion> { [Folder] = new(RemoteModVersionKind.Banned) }, [], new HashSet<string>()));

        _builder.UpdateStatuses.Apply(new ModUpdateCheckResult(
            [], new Dictionary<string, RemoteModVersion> { [Folder] = new(RemoteModVersionKind.Available, DateTimeOffset.UnixEpoch) }, [], new HashSet<string>()));

        var row = library.Mods.Single(mod => mod.Folder == Folder);
        await Assert.That(row.HasWarning).IsFalse();
        await Assert.That(row.StatusText).IsNotEqualTo("Banned on Workshop");
    }
}