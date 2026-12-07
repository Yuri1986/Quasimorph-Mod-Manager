using NSubstitute;

using QMM.App.Library.Abstractions;
using QMM.App.Library.Models;
using QMM.App.Library.ViewModels;
using QMM.Core.Library.Models;
using QMM.Core.LoadFailures.Models;
using QMM.Core.ModUpdates.Models;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Library.WhenDecoratingRows;

/// <summary>
/// The row decorator: each row's active state and load position follow the staged Active list; the status, the load
/// failure from Player.log and the ban warning from the last update check are set on it.
/// </summary>
public class ForStateAndWarnings
{
    private static readonly DateTimeOffset LoggedAt = new(2026, 11, 29, 14, 2, 0, TimeSpan.Zero);

    private readonly MainWindowViewModelBuilder _builder = new();
    private readonly LibraryFixture _fixture = new();

    private static ModRowViewModel Row(InstalledMod mod) =>
        new(mod, mod.Folder, "Source", Substitute.For<IModRowActions>());

    private static ModRowDecoration Decoration(
        IReadOnlyList<InstalledMod> mods,
        ModLoadOrder? staged,
        IReadOnlyList<string> active,
        PlayerLogReport? loadFailures = null) =>
        new(staged, active, mods, LibraryFixture.Snapshot(mods, staged).Problems, loadFailures);

    [Test]
    public async Task ActiveRows_GetTheirPlaceInTheStagedActiveList()
    {
        var mods = new[] { _fixture.Mod("A", "A"), _fixture.Mod("B", "B"), _fixture.Mod("C", "C") };
        var rows = mods.Select(Row).ToList();

        _builder.BuildRowDecorator().Decorate(rows, Decoration(mods, new ModLoadOrder(["C", "A"], []), ["C", "A"]));

        await Assert.That(rows.Select(row => (row.IsActive, row.LoadPosition))).IsEquivalentTo(
            [(true, (int?)2), (false, null), (true, 1)]);
        await Assert.That(rows.All(row => !string.IsNullOrEmpty(row.StatusText))).IsTrue();
    }

    [Test]
    public async Task ALoadFailure_IsMatchedToItsFolder_IgnoringCase_WhereTheOsDoes()
    {
        var mods = new[] { _fixture.Mod("MCM", "MCM"), _fixture.Mod("B", "B") };
        var rows = mods.Select(Row).ToList();
        var report = new PlayerLogReport(LoggedAt, [new ModLoadFailure("mcm", "Could not load MCM")]);
        _builder.AppDataLocation = new FixedAppDataLocation(Path.GetTempPath()) { PathComparison = StringComparison.OrdinalIgnoreCase };

        _builder.BuildRowDecorator().Decorate(rows, Decoration(mods, null, [], report));

        await Assert.That(rows[0].LoadFailure).Contains("Could not load MCM");
        await Assert.That(rows[1].LoadFailure).IsNull();
    }

    [Test]
    public async Task ALoadFailure_IsMatchedToItsFolderOnly_WhereTheOsComparesPathsExactly()
    {
        var mods = new[] { _fixture.Mod("Mod", "Upper"), _fixture.Mod("mod", "Lower") };
        var rows = mods.Select(Row).ToList();
        var report = new PlayerLogReport(LoggedAt, [new ModLoadFailure("mod", "Could not load the lower-case mod")]);
        _builder.AppDataLocation = new FixedAppDataLocation(Path.GetTempPath()) { PathComparison = StringComparison.Ordinal };

        _builder.BuildRowDecorator().Decorate(rows, Decoration(mods, null, [], report));

        await Assert.That(rows[0].LoadFailure).IsNull();
        await Assert.That(rows[1].LoadFailure).Contains("Could not load the lower-case mod");
    }

    [Test]
    public async Task ABannedWorkshopMod_GetsTheBanWarning()
    {
        const string folder = "3348894966 Double Backpack Size";
        var mods = new[] { _fixture.Mod(folder, "DoubleBackpackSize", new WorkshopModSource(3348894966)), _fixture.Mod("B", "B") };
        var rows = mods.Select(Row).ToList();
        _builder.UpdateStatuses.Apply(new ModUpdateCheckResult(
            [],
            new Dictionary<string, RemoteModVersion> { [folder] = new(RemoteModVersionKind.Banned, BanReason: "Malware") },
            [], new HashSet<string>()));

        _builder.BuildRowDecorator().Decorate(rows, Decoration(mods, null, []));

        await Assert.That(rows[0].BanWarning).StartsWith("Steam banned this Workshop item (Malware).");
        await Assert.That(rows[0].StatusText).IsEqualTo("Banned on Workshop");
        await Assert.That(rows[1].BanWarning).IsNull();
    }
}