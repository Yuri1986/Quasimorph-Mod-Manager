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
/// The file names and keys come from the spec, which wrote them from memory. They are unverified until F25 checks
/// them on a real Heroic install, so parsing is lenient: <c>installed.json</c> may be an object with an
/// <c>installed</c> array or a bare array, and <c>winePrefix</c> may sit under the app name or at the root.
/// </remarks>
public sealed class HeroicGogLibrary(
    IFileSystem fileSystem,
    ISystemEnvironment environment,
    ILogger<HeroicGogLibrary> logger) : IHeroicGogLibrary
{
    private const string FlatpakId = "com.heroicgameslauncher.hgl";

    private static readonly JsonDocumentOptions JsonOptions = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip,
    };

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> GetInstallPathsAsync(CancellationToken cancellationToken = default)
    {
        var paths = new List<string>();
        foreach (var root in GetConfigRoots())
        {
            var file = fileSystem.Path.Combine(root, "gog_store", "installed.json");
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
            var file = fileSystem.Path.Combine(root, "GamesConfig", $"{QuasimorphGame.GogProductId}.json");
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
        if (!fileSystem.File.Exists(file))
        {
            return null;
        }

        var stream = fileSystem.File.OpenRead(file);
        await using (stream.ConfigureAwait(false))
        {
            try
            {
                return await JsonDocument.ParseAsync(stream, JsonOptions, cancellationToken).ConfigureAwait(false);
            }
            catch (JsonException exception)
            {
                logger.LogWarning(exception, "Ignoring malformed Heroic file {File}", file);
                return null;
            }
        }
    }

    private IEnumerable<string> GetConfigRoots()
    {
        var configHome = environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
        var home = environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrEmpty(configHome) && fileSystem.Path.IsPathFullyQualified(configHome))
        {
            yield return fileSystem.Path.Combine(configHome, "heroic");
        }
        else if (!string.IsNullOrEmpty(home))
        {
            yield return fileSystem.Path.Combine(home, ".config", "heroic");
        }

        if (!string.IsNullOrEmpty(home))
        {
            yield return fileSystem.Path.Combine(home, ".var", "app", FlatpakId, "config", "heroic");
        }
    }
}