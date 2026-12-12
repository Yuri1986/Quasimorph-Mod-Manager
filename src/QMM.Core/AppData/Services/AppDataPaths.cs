using QMM.Core.AppData.Abstractions;
using QMM.Core.AppData.Models;
using QMM.Core.Storage.Abstractions;

namespace QMM.Core.AppData.Services;

/// <summary>
/// <see cref="IAppDataPaths" /> rooted at the <c>--app-data</c> folder when one is given, otherwise at the platform
/// default from <see cref="IAppDataLocation" />.
/// </summary>
public sealed class AppDataPaths : IAppDataPaths
{
    public AppDataPaths(AppDataOptions options, IAppDataLocation location, IPathContainment containment)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(location);
        ArgumentNullException.ThrowIfNull(containment);

        if (string.IsNullOrWhiteSpace(options.RootOverride))
        {
            Root = location.GetDefaultRoot();
            DefaultRoot = Root;
        }
        else
        {
            Root = Path.GetFullPath(options.RootOverride);
            DefaultRoot = IsDefault(Root, location, containment) ? Root : null;
        }
    }

    /// <inheritdoc />
    public string Root { get; }

    /// <inheritdoc />
    public string? DefaultRoot { get; }

    /// <inheritdoc />
    public string SettingsFile => Path.Combine(Root, "settings.json");

    /// <inheritdoc />
    public string StateFile => Path.Combine(Root, "state.json");

    /// <inheritdoc />
    public string QueueFile => Path.Combine(Root, "queue.json");

    /// <inheritdoc />
    public string ModListsFile => Path.Combine(Root, "modlists.json");

    /// <inheritdoc />
    public string LogsFolder => Path.Combine(Root, "logs");

    /// <inheritdoc />
    public string StagingFolder => Path.Combine(Root, "staging");

    /// <inheritdoc />
    public string TrashFolder => Path.Combine(Root, "trash");

    /// <inheritdoc />
    public string SecretsFolder => Path.Combine(Root, "secrets");

    /// <inheritdoc />
    public string GitHubCacheFile => Path.Combine(Root, "github-cache.json");

    /// <inheritdoc />
    public string WebViewFolder => Path.Combine(Root, "webview");

    /// <inheritdoc />
    public string SteamCmdFolder => Path.Combine(Root, "steamcmd");

    /// <inheritdoc />
    public string WorkshopScriptFile => Path.Combine(Root, "workshop.js");

    private static bool IsDefault(string root, IAppDataLocation location, IPathContainment containment)
    {
        string defaultRoot;
        try
        {
            defaultRoot = location.GetDefaultRoot();
        }
        catch (InvalidOperationException)
        {
            // No default folder (no home folder): the --app-data folder can't be it.
            return false;
        }

        return containment.IsSame(root, defaultRoot);
    }
}