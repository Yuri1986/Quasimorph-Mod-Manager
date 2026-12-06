using System.Collections.Frozen;
using System.Collections.ObjectModel;

using QMM.Core.Operations.Abstractions;
using QMM.Core.Operations.Models;
using QMM.Core.Settings.Models;

namespace QMM.Core.Operations.Services;

/// <summary>
/// <see cref="IOperationRequirementsCatalogue" /> for the spec's settings table ("Required by") and Rule 5.
/// </summary>
public sealed class OperationRequirementsCatalogue : IOperationRequirementsCatalogue
{
    private const SettingKey Game = SettingKey.GameFolder;
    private const SettingKey Mods = SettingKey.ModsFolder;
    private const SettingKey GameData = SettingKey.GameDataFolder;
    private const SettingKey SteamCmd = SettingKey.SteamCmdFolder;

    // The table is constant, so it is built once for every instance; every Operation has an entry.
    private static readonly OperationRequirements[] Entries =
    [
        Entry(Operation.Scan, "scan the mods folder", false, Game, Mods),
        Entry(Operation.AddFromWorkshop, "add Workshop mods", false, Game, Mods, SteamCmd),
        Entry(Operation.AddFromGitHub, "add GitHub mods", false, Game, Mods),
        Entry(Operation.Install, "install mods", true, Game, Mods),
        Entry(Operation.DownloadQueue, "run the download queue", true, Game, Mods, SteamCmd),
        Entry(Operation.CheckForModUpdates, "check for mod updates", false, Game, Mods),
        Entry(Operation.Update, "update mods", true, Game, Mods, SteamCmd),
        Entry(Operation.SyncUnknown, "sync unknown mods", true, Game, Mods, SteamCmd),
        Entry(Operation.EnableDisable, "enable or disable mods", true, Game, Mods, GameData),
        Entry(Operation.Reorder, "change the load order", true, Game, Mods, GameData),
        Entry(Operation.CleanUpModList, "clean up the mod list", true, Game, Mods, GameData),
        Entry(Operation.Remove, "remove mods", true, Game, Mods),
        Entry(Operation.Launch, "launch the game", false, Game),
        Entry(Operation.LoadFailurePanel, "show load failures", false, Game, Mods, GameData),
        Entry(Operation.OpenModsFolder, "open the mods folder", false, Game, Mods),
        Entry(Operation.OpenGameDataFolder, "open the game data folder", false, GameData),
    ];

    private static readonly FrozenDictionary<Operation, OperationRequirements> Requirements =
        Entries.ToFrozenDictionary(entry => entry.Operation);

    private static readonly ReadOnlyCollection<SettingKey> AllRequiredSettings =
        Entries.SelectMany(entry => entry.Settings).Distinct().Order().ToList().AsReadOnly();

    /// <inheritdoc />
    public IReadOnlyList<SettingKey> RequiredSettings => AllRequiredSettings;

    /// <inheritdoc />
    public OperationRequirements Get(Operation operation) =>
        Requirements.TryGetValue(operation, out var requirements)
            ? requirements
            : throw new ArgumentOutOfRangeException(nameof(operation), operation, "Unknown operation.");

    private static OperationRequirements Entry(
        Operation operation,
        string action,
        bool requiresGameClosed,
        params SettingKey[] settings) =>
        new(operation, action, requiresGameClosed ? [.. settings, SettingKey.GameProcessNames] : settings, requiresGameClosed);
}