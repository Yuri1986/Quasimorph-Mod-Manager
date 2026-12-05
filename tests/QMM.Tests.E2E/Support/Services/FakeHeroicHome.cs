using System.Text.Json;
using System.Text.Json.Nodes;

using QMM.Tests.E2E.Support.Models;

namespace QMM.Tests.E2E.Support.Services;

/// <summary>
/// A temporary home folder in which Heroic "installed" Quasimorph: <c>gog_store/installed.json</c> naming the game
/// folder and <c>GamesConfig/1429058266.json</c> naming the Wine prefix, at the native or the Flatpak config path
/// (spec "Auto-detection", checked against ludusavi's Heroic reader). The Native and Flatpak layouts use the real
/// prefix <c>wineboot</c> made, so the game data folder sits where Wine really puts <c>AppData/LocalLow</c>; the
/// Proton layout builds a <c>pfx/drive_c/users/steamuser</c> prefix by hand, since real Proton needs Steam. QMM is
/// started with this folder as <c>HOME</c>, so its trash is here too. Deletes everything it made when disposed.
/// </summary>
public sealed class FakeHeroicHome : IDisposable
{
    private const string GogAppName = "1429058266";
    private const string GameDataRelative = "AppData/LocalLow/Magnum Scriptum LTD/Quasimorph";

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    private readonly string? _createdDataFolder;
    private readonly HeroicLayout _layout;
    private readonly string _config;
    private readonly string _prefix;

    /// <summary>
    /// Makes the home folder and the game data folder (with an empty <c>modprefs.json</c>); call
    /// <see cref="InstallGame" /> to write Heroic's files.
    /// </summary>
    public FakeHeroicHome(HeroicLayout layout, string winePrefix)
    {
        ArgumentNullException.ThrowIfNull(winePrefix);

        _layout = layout;
        Home = Directory.CreateTempSubdirectory("qmm-heroic-home-").FullName;
        _config = layout == HeroicLayout.Flatpak
            ? Path.Combine(Home, ".var", "app", "com.heroicgameslauncher.hgl", "config", "heroic")
            : Path.Combine(Home, ".config", "heroic");

        if (layout == HeroicLayout.Proton)
        {
            _prefix = Path.Combine(Home, "Games", "Heroic", "Prefixes", "Quasimorph");
            GameDataFolder = Path.Combine(_prefix, "pfx", "drive_c", "users", "steamuser", GameDataRelative);
        }
        else
        {
            _prefix = winePrefix;
            var wineUser = Path.Combine(winePrefix, "drive_c", "users", Environment.UserName);
            WineLocalLowExisted = Directory.Exists(Path.Combine(wineUser, "AppData", "LocalLow"));
            GameDataFolder = Path.Combine(wineUser, GameDataRelative);
        }

        // The game makes its data folder on first start; detection only finds folders that exist.
        if (!Directory.Exists(GameDataFolder))
        {
            Directory.CreateDirectory(GameDataFolder);
            _createdDataFolder = GameDataFolder;
        }

        File.WriteAllText(Path.Combine(GameDataFolder, "modprefs.json"), """{ "Order": [], "Disabled": [] }""");
    }

    /// <summary>
    /// The fake home folder, passed to QMM as <c>HOME</c>.
    /// </summary>
    public string Home { get; }

    /// <summary>
    /// The game data folder QMM should detect.
    /// </summary>
    public string GameDataFolder { get; }

    /// <summary>
    /// Whether <c>wineboot</c> had made <c>AppData/LocalLow</c> for the current user (always <see langword="false" /> for
    /// the hand-made Proton prefix).
    /// </summary>
    public bool WineLocalLowExisted { get; }

    /// <summary>
    /// The freedesktop trash QMM uses with this home: <c>~/.local/share/Trash/files</c>.
    /// </summary>
    public string TrashFiles => Path.Combine(Home, ".local", "share", "Trash", "files");

    /// <summary>
    /// Writes Heroic's library entry for Quasimorph in <paramref name="gameFolder" /> and its per-game config with the
    /// Wine prefix.
    /// </summary>
    public void InstallGame(string gameFolder)
    {
        var installed = new JsonObject
        {
            ["installed"] = new JsonArray(new JsonObject
            {
                ["appName"] = GogAppName,
                ["install_path"] = gameFolder,
                ["platform"] = "windows",
            }),
        };
        Write(Path.Combine(_config, "gog_store", "installed.json"), installed);

        var gameConfig = new JsonObject
        {
            [GogAppName] = new JsonObject
            {
                ["winePrefix"] = _prefix,
                ["wineVersion"] = new JsonObject { ["type"] = _layout == HeroicLayout.Proton ? "proton" : "wine" },
            },
        };
        Write(Path.Combine(_config, "GamesConfig", $"{GogAppName}.json"), gameConfig);
    }

    public void Dispose()
    {
        TryDelete(Home);
        if (_createdDataFolder is not null)
        {
            TryDelete(_createdDataFolder);
        }
    }

    private static void Write(string path, JsonNode content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content.ToJsonString(Indented));
    }

    private static void TryDelete(string folder)
    {
        try
        {
            Directory.Delete(folder, recursive: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // QMM or gio may still hold a file for a moment; the runner's temp folder is thrown away anyway.
        }
    }
}