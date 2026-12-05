using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

using QMM.Tests.E2E.Support.Models;

namespace QMM.Tests.E2E.Support.Services;

/// <summary>
/// A fake Quasimorph install in a temp folder, never a real one: a game folder that passes the Game folder validator
/// (<c>Quasimorph.exe</c>, <c>Quasimorph_Data/</c>, <c>mods/</c>), a game data folder with <c>modprefs.json</c>, an empty
/// app data folder for <c>--app-data</c>, and a SteamCMD stub (an empty <c>steamcmd.exe</c> and <c>steamcmd.sh</c>) for flows that never run
/// SteamCMD but need its setting valid so the first-run wizard stays closed. Deletes everything when disposed.
/// </summary>
public sealed class FakeGameInstall : IDisposable
{
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    private readonly List<string> _order = [];

    /// <summary>
    /// Makes the fake install in a new temp folder.
    /// </summary>
    /// <param name="gameDataFolder">An existing game data folder to use instead of a new one, for example inside a
    /// Wine prefix (the Linux confirmation flows); it gets a fresh <c>modprefs.json</c> and isn't deleted.</param>
    public FakeGameInstall(string? gameDataFolder = null)
    {
        Root = Directory.CreateTempSubdirectory("qmm-e2e-").FullName;
        GameFolder = Path.Combine(Root, "game");
        ModsFolder = Path.Combine(GameFolder, "mods");
        GameDataFolder = gameDataFolder ?? Path.Combine(Root, "game data");
        AppDataFolder = Path.Combine(Root, "app data");
        SteamCmdStubFolder = Path.Combine(Root, "steamcmd stub");

        Directory.CreateDirectory(Path.Combine(GameFolder, "Quasimorph_Data"));
        Directory.CreateDirectory(ModsFolder);
        File.WriteAllBytes(Path.Combine(GameFolder, "Quasimorph.exe"), []);
        Directory.CreateDirectory(GameDataFolder);
        Directory.CreateDirectory(AppDataFolder);
        Directory.CreateDirectory(SteamCmdStubFolder);
        File.WriteAllBytes(Path.Combine(SteamCmdStubFolder, "steamcmd.exe"), []);
        File.WriteAllBytes(Path.Combine(SteamCmdStubFolder, "steamcmd.sh"), []);
        WriteModPrefs();
    }

    /// <summary>
    /// The temp folder that holds everything.
    /// </summary>
    public string Root { get; }

    /// <summary>
    /// The fake game folder.
    /// </summary>
    public string GameFolder { get; }

    /// <summary>
    /// The game folder's <c>mods</c> folder (the derived Mods folder).
    /// </summary>
    public string ModsFolder { get; }

    /// <summary>
    /// The fake game data folder, with <c>modprefs.json</c>.
    /// </summary>
    public string GameDataFolder { get; }

    /// <summary>
    /// The folder passed to QMM as <c>--app-data</c>.
    /// </summary>
    public string AppDataFolder { get; }

    /// <summary>
    /// A folder with an empty <c>steamcmd.exe</c> and <c>steamcmd.sh</c>: valid for the settings, but it can't download anything.
    /// </summary>
    public string SteamCmdStubFolder { get; }

    /// <summary>
    /// QMM's <c>settings.json</c> in the app data folder.
    /// </summary>
    public string SettingsFile => Path.Combine(AppDataFolder, "settings.json");

    /// <summary>
    /// QMM's <c>modlists.json</c> in the app data folder.
    /// </summary>
    public string ModListsFile => Path.Combine(AppDataFolder, "modlists.json");

    /// <summary>
    /// The game's <c>Player.log</c> in the game data folder.
    /// </summary>
    public string PlayerLogFile => Path.Combine(GameDataFolder, "Player.log");

    /// <summary>
    /// Adds a mod folder with a manifest, enabled and last in the load order.
    /// </summary>
    /// <param name="folder">The mod's folder name in the mods folder.</param>
    /// <param name="uniqueModName">The manifest's <c>UniqueModName</c>.</param>
    /// <param name="dependencies">The manifest's <c>Dependencies</c> (other mods' UniqueModName values).</param>
    /// <returns>The mod's folder.</returns>
    public string AddMod(string folder, string uniqueModName, params string[] dependencies)
    {
        var path = AddCopy(folder, uniqueModName, dependencies);
        _order.Add(uniqueModName);
        WriteModPrefs();
        return path;
    }

    /// <summary>
    /// Adds a mod folder with a manifest but leaves the load order alone, as a second copy of a mod already in it.
    /// </summary>
    /// <param name="folder">The mod's folder name in the mods folder.</param>
    /// <param name="uniqueModName">The manifest's <c>UniqueModName</c>.</param>
    /// <param name="dependencies">The manifest's <c>Dependencies</c>.</param>
    /// <returns>The mod's folder.</returns>
    public string AddCopy(string folder, string uniqueModName, params string[] dependencies)
    {
        var path = Path.Combine(ModsFolder, folder);
        Directory.CreateDirectory(path);
        var manifest = new JsonObject
        {
            ["UniqueModName"] = uniqueModName,
            ["Assemblies"] = new JsonArray(),
            ["Dependencies"] = new JsonArray([.. dependencies.Select(name => JsonValue.Create(name))]),
        };
        File.WriteAllText(Path.Combine(path, "modmanifest.json"), manifest.ToJsonString(Indented));
        return path;
    }

    /// <summary>
    /// Writes <c>settings.json</c> with the game folder and the game data folder, the SteamCMD stub when
    /// <paramref name="withSteamCmdStub" /> is set (otherwise QMM's default <c>&lt;AppData&gt;/steamcmd</c>, not yet
    /// bootstrapped, applies), and the startup update checks off so no network call races the flow.
    /// </summary>
    public void WriteSettings(bool withSteamCmdStub)
    {
        var settings = new JsonObject
        {
            ["schemaVersion"] = 1,
            ["gameFolder"] = GameFolder,
            ["gameDataFolder"] = GameDataFolder,
            ["checkQmmUpdatesOnStartup"] = false,
            ["checkModUpdatesOnStartup"] = false,
        };
        if (withSteamCmdStub)
        {
            settings["steamCmdFolder"] = SteamCmdStubFolder;
        }

        File.WriteAllText(SettingsFile, settings.ToJsonString(Indented));
    }

    /// <summary>
    /// Writes a <c>settings.json</c> that only turns the startup update checks off. No folder is set, so the first-run
    /// wizard still opens, but no "QMM update available" prompt (the runner sees the published releases) covers it.
    /// </summary>
    public void WriteStartupChecksOff()
    {
        var settings = new JsonObject
        {
            ["schemaVersion"] = 1,
            ["checkQmmUpdatesOnStartup"] = false,
            ["checkModUpdatesOnStartup"] = false,
        };
        File.WriteAllText(SettingsFile, settings.ToJsonString(Indented));
    }

    /// <summary>
    /// Sets one value in <c>settings.json</c>, keeping the others (call <see cref="WriteSettings" /> first).
    /// </summary>
    public void SetSetting(string key, JsonNode value)
    {
        var settings = ReadSettings() ?? throw new InvalidOperationException("Write settings.json first.");
        settings[key] = value;
        File.WriteAllText(SettingsFile, settings.ToJsonString(Indented));
    }

    /// <summary>
    /// Records <paramref name="folder" /> in QMM's <c>state.json</c> as installed from the Workshop, as an earlier install
    /// would have, keeping the other entries.
    /// </summary>
    /// <param name="folder">The mod's folder name in the mods folder.</param>
    /// <param name="uniqueModName">The mod's UniqueModName.</param>
    /// <param name="workshopId">Its Workshop ID.</param>
    /// <param name="timeUpdated">The Workshop version installed; an old time makes the mod outdated.</param>
    public void RecordWorkshopInstall(string folder, string uniqueModName, ulong workshopId, DateTimeOffset timeUpdated)
    {
        var stateFile = Path.Combine(AppDataFolder, "state.json");
        var state = File.Exists(stateFile) ? JsonNode.Parse(File.ReadAllText(stateFile))!.AsObject() : new JsonObject { ["schemaVersion"] = 1, ["mods"] = new JsonObject() };
        state["mods"]![folder] = new JsonObject
        {
            ["folder"] = folder,
            ["title"] = folder,
            ["uniqueModName"] = uniqueModName,
            ["source"] = new JsonObject { ["kind"] = "workshop", ["workshopId"] = workshopId },
            ["timeUpdated"] = timeUpdated.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
            ["installedAt"] = timeUpdated.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
        };
        File.WriteAllText(stateFile, state.ToJsonString(Indented));
    }

    /// <summary>
    /// The timestamped <c>modprefs.json</c> backups QMM keeps next to it before every write.
    /// </summary>
    public IReadOnlyList<string> ModPrefsBackups() =>
        [.. Directory.EnumerateFiles(GameDataFolder, "modprefs.json.qmm-*.bak")];

    /// <summary>
    /// Reads <c>settings.json</c>, or <see langword="null" /> when QMM hasn't written it.
    /// </summary>
    public JsonObject? ReadSettings() =>
        File.Exists(SettingsFile) ? JsonNode.Parse(File.ReadAllText(SettingsFile))?.AsObject() : null;

    /// <summary>
    /// Whether QMM's <c>state.json</c> contains <paramref name="text" />; <see langword="false" /> while it doesn't exist
    /// yet or QMM is writing it. QMM records an install after its files are in place (and after the old version left),
    /// so a scenario waits on this, never reads the file right after the mod's files appear.
    /// </summary>
    public bool StateContains(string text) =>
        TryRead(Path.Combine(AppDataFolder, "state.json"))?.Contains(text, StringComparison.Ordinal) == true;

    /// <summary>
    /// The text of a file in the mods folder, or <see langword="null" /> while it is missing or being written, as during
    /// an update's swap, when the mod's folder is briefly renamed away.
    /// </summary>
    /// <param name="relativePath">The file's path under the mods folder.</param>
    public string? TryReadModFile(string relativePath) => TryRead(Path.Combine(ModsFolder, relativePath));

    /// <summary>
    /// Reads the game data folder's <c>modprefs.json</c>.
    /// </summary>
    public ModPrefsContent ReadModPrefs()
    {
        var prefs = JsonNode.Parse(File.ReadAllText(Path.Combine(GameDataFolder, "modprefs.json")))!.AsObject();
        return new ModPrefsContent(Names(prefs["Order"]), Names(prefs["Disabled"]));
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Root, recursive: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // QMM or SteamCMD may still hold a file for a moment; the runner's temp folder is thrown away anyway.
        }
    }

    // UnauthorizedAccessException: Windows refuses to open a file that is being replaced.
    private static string? TryRead(string path)
    {
        try
        {
            return File.ReadAllText(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static List<string> Names(JsonNode? list) =>
        list is JsonArray array ? [.. array.Select(item => item!.GetValue<string>())] : [];

    private void WriteModPrefs()
    {
        var prefs = new JsonObject
        {
            ["Order"] = new JsonArray([.. _order.Select(name => JsonValue.Create(name))]),
            ["Disabled"] = new JsonArray(),
        };
        File.WriteAllText(Path.Combine(GameDataFolder, "modprefs.json"), prefs.ToJsonString(Indented));
    }
}