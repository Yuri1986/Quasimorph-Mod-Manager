using QMM.App.Library.ViewModels;
using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Core.ModUpdates.Models;
using QMM.Tests.Common.ModBackups.Services;
using QMM.Tests.Common.ModUpdates.Services;

namespace QMM.Tests.Common.Library.Services;

/// <summary>
/// Builds installed mods and library snapshots without a file system. Problems come from the real
/// <see cref="ModProblemDetector" />.
/// </summary>
public sealed class LibraryFixture
{
    private readonly string _modsFolder = Path.Combine(Path.GetTempPath(), "qmm-fixture", "mods");

    /// <summary>
    /// A mod with a valid manifest.
    /// </summary>
    public InstalledMod Mod(
        string folder,
        string uniqueModName,
        ModSource? source = null,
        IReadOnlyList<string>? dependencies = null,
        ModStateEntry? state = null) =>
        new(
            folder,
            Path.Combine(_modsFolder, folder),
            new ManifestReadResult(
                ManifestStatus.Valid,
                new ModManifest(uniqueModName, [$"{uniqueModName}.dll"], dependencies ?? []),
                null),
            source ?? new ManualModSource(),
            state,
            null);

    /// <summary>
    /// A folder without a manifest.
    /// </summary>
    public InstalledMod WithoutManifest(string folder) =>
        new(folder, Path.Combine(_modsFolder, folder), ManifestReadResult.Missing, new ManualModSource(), null, null);

    /// <summary>
    /// A snapshot of <paramref name="mods" /> with the problems the detector finds.
    /// </summary>
    public static LibrarySnapshot Snapshot(IReadOnlyList<InstalledMod> mods, ModLoadOrder? loadOrder = null) =>
        new(mods, loadOrder, new ModProblemDetector().Detect(mods, loadOrder));

    /// <summary>
    /// A row for <paramref name="mod" />, titled by its folder, whose actions and update commands do nothing and whose
    /// Back up goes to a recording workflow no test reads.
    /// </summary>
    public static ModRowViewModel Row(InstalledMod mod) =>
        new(mod, mod.Folder, "Source", new IdleModRowActions(), new IdleModRowUpdates(), new RecordingModBackupWorkflow());

    /// <summary>
    /// An update check that found <paramref name="version" /> for the mod in <paramref name="folder" /> and nothing
    /// else.
    /// </summary>
    public static ModUpdateCheckResult UpdateCheckFound(string folder, RemoteModVersion version) =>
        new([], new Dictionary<string, RemoteModVersion> { [folder] = version }, [], new HashSet<string>());

    /// <summary>
    /// The install from spec acceptance tests 1 and 6: a Workshop mod with an ID in its folder name, the manual
    /// <c>MCM</c> folder and its Workshop copy (a duplicate <c>Crynano_ModConfigMenu</c>), a mod that depends on it,
    /// and a disabled manual mod. The load order lists all of them.
    /// </summary>
    public LibrarySnapshot ExistingInstall() => Snapshot(
        [
            Mod("3348894966 Double Backpack Size", "DoubleBackpackSize", new WorkshopModSource(3348894966)),
            Mod("3469678797 Mod Configuration Menu", "Crynano_ModConfigMenu", new WorkshopModSource(3469678797)),
            Mod("blvcknwh1te_QM_MCM_IngameMenu", "blvcknwh1te_QM_MCM_IngameMenu", dependencies: ["Crynano_ModConfigMenu"]),
            Mod("MCM", "Crynano_ModConfigMenu"),
            Mod("ShowHunger", "ShowHunger"),
        ],
        new ModLoadOrder(
            ["DoubleBackpackSize", "Crynano_ModConfigMenu", "blvcknwh1te_QM_MCM_IngameMenu", "ShowHunger"],
            ["ShowHunger"]));

    /// <summary>
    /// The observed case from the spec ("Enable, disable and load order") and acceptance test 9:
    /// <c>blvcknwh1te_QM_MCM_IngameMenu</c> comes before its dependency <c>Crynano_ModConfigMenu</c> in the load order.
    /// </summary>
    public LibrarySnapshot ObservedMcmOrder() => Snapshot(
        [
            Mod("3348894966 Double Backpack Size", "DoubleBackpackSize", new WorkshopModSource(3348894966)),
            Mod("3469678797 Mod Configuration Menu", "Crynano_ModConfigMenu", new WorkshopModSource(3469678797)),
            Mod("blvcknwh1te_QM_MCM_IngameMenu", "blvcknwh1te_QM_MCM_IngameMenu", dependencies: ["Crynano_ModConfigMenu"]),
            Mod("ShowHunger", "ShowHunger"),
        ],
        new ModLoadOrder(
            ["DoubleBackpackSize", "blvcknwh1te_QM_MCM_IngameMenu", "Crynano_ModConfigMenu", "ShowHunger"],
            []));
}