using System.IO.Abstractions;
using System.Text.Json;

using Microsoft.Extensions.Logging;

using QMM.Core.GameDetection.Abstractions;
using QMM.Core.GameDetection.Models;
using QMM.Core.Host.Abstractions;

namespace QMM.Platform.Linux.GameDetection.Services;

/// <summary>
/// Reads Heroic's GOG library and per-game config from the native config folder (<c>$XDG_CONFIG_HOME/heroic</c>,
/// default <c>~/.config/heroic</c>) and the Flatpak one (<c>~/.var/app/com.heroicgameslauncher.hgl/config/heroic</c>).
/// </summary>
/// <remarks>
/// F25 checked the file names and keys against code that reads real Heroic installs (ludusavi 0.31.0): an object
/// with an <c>installed</c> array of entries with <c>appName</c> and <c>install_path</c>, and <c>winePrefix</c> under
/// the app name. They are not yet checked on a real machine, so parsing stays lenient: a bare array and a root-level
/// <c>winePrefix</c> are accepted too.
/// </remarks>
public sealed class HeroicGogLibrary : IHeroicGogLibrary
{
    private const string FlatpakId = "com.heroicgameslauncher.hgl";

    private static readonly JsonDocumentOptions JsonOptions = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip,
    };

    private readonly IFileSystem _fileSystem;
    private readonly ISystemEnvironment _environment;
    private readonly ILogger<HeroicGogLibrary> _logger;

    public HeroicGogLibrary(
        IFileSystem fileSystem,
        ISystemEnvironment environment,
        ILogger<HeroicGogLibrary> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(logger);
        _fileSystem = fileSystem;
        _environment = environment;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> GetInstallPathsAsync(CancellationToken cancellationToken = default)
    {
        var paths = new List<string>();
        foreach (var root in GetConfigRoots())
        {
            var file = _fileSystem.Path.Combine(root, "gog_store", "installed.json");
            using var document = await TryLoadAsync(file, cancellationToken).ConfigureAwait(false);
            if (document is not null)
            {
                paths.AddRange(ReadInstallPaths(document.RootElement));
            }
        }

        return paths;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> GetWinePrefixesAsync(CancellationToken cancellationToken = default)
    {
        var prefixes = new List<string>();
        foreach (var root in GetConfigRoots())
        {
            var file = _fileSystem.Path.Combine(root, "GamesConfig", $"{QuasimorphGame.GogProductId}.json");
            using var document = await TryLoadAsync(file, cancellationToken).ConfigureAwait(false);
            if (document is not null && ReadWinePrefix(document.RootElement) is { } prefix)
            {
                prefixes.Add(prefix);
            }
        }

        return prefixes;
    }

    private static IEnumerable<string> ReadInstallPaths(JsonElement root)
    {
        var entries = root.ValueKind switch
        {
            JsonValueKind.Array => root,
            JsonValueKind.Object when root.TryGetProperty("installed", out var installed)
                                      && installed.ValueKind == JsonValueKind.Array => installed,
            _ => default,
        };
        if (entries.ValueKind != JsonValueKind.Array)
        {
            yield break;
        }

        foreach (var entry in entries.EnumerateArray())
        {
            if (entry.ValueKind == JsonValueKind.Object
                && ReadString(entry, "appName") == QuasimorphGame.GogProductId
                && ReadString(entry, "install_path") is { Length: > 0 } path)
            {
                yield return path;
            }
        }
    }

    private static string? ReadWinePrefix(JsonElement root)
    {
        return root.ValueKind != JsonValueKind.Object
            ? null
            : root.TryGetProperty(QuasimorphGame.GogProductId, out var game)
            && game.ValueKind == JsonValueKind.Object
            && ReadString(game, "winePrefix") is { Length: > 0 } prefix
            ? prefix
            : ReadString(root, "winePrefix") is { Length: > 0 } rootPrefix ? rootPrefix : null;
    }

    private static string? ReadString(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private async Task<JsonDocument?> TryLoadAsync(string file, CancellationToken cancellationToken)
    {
        if (!_fileSystem.File.Exists(file))
        {
            return null;
        }

        try
        {
            var stream = _fileSystem.File.OpenRead(file);
            await using (stream.ConfigureAwait(false))
            {
                return await JsonDocument.ParseAsync(stream, JsonOptions, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (JsonException exception)
        {
            _logger.LogWarning(exception, "Ignoring malformed Heroic file {File}", file);
            return null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Ignoring unreadable Heroic file {File}", file);
            return null;
        }
    }

    private IEnumerable<string> GetConfigRoots()
    {
        var configHome = _environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
        var home = _environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrEmpty(configHome) && _fileSystem.Path.IsPathFullyQualified(configHome))
        {
            yield return _fileSystem.Path.Combine(configHome, "heroic");
        }
        else if (!string.IsNullOrEmpty(home))
        {
            yield return _fileSystem.Path.Combine(home, ".config", "heroic");
        }

        if (!string.IsNullOrEmpty(home))
        {
            yield return _fileSystem.Path.Combine(home, ".var", "app", FlatpakId, "config", "heroic");
        }
    }
}