namespace QMM.Core.AppData.Abstractions;

/// <summary>
/// The folders and files QMM keeps in <c>&lt;AppData&gt;</c>: the platform default, or the <c>--app-data</c> folder.
/// Every path is absolute and lies under <see cref="Root" />. Nothing is created on disk.
/// </summary>
public interface IAppDataPaths
{
    /// <summary>
    /// <c>&lt;AppData&gt;</c> itself.
    /// </summary>
    string Root { get; }

    /// <summary>
    /// <see cref="Root" /> when it is the platform's default <c>&lt;AppData&gt;</c> folder: always when no
    /// <c>--app-data</c> folder is given, and when the given one is the default folder. <see langword="null" /> when
    /// another folder is used or the default can't be determined.
    /// </summary>
    string? DefaultRoot { get; }

    /// <summary>
    /// <c>&lt;AppData&gt;/settings.json</c>.
    /// </summary>
    string SettingsFile { get; }

    /// <summary>
    /// <c>&lt;AppData&gt;/state.json</c>: where each installed mod came from.
    /// </summary>
    string StateFile { get; }

    /// <summary>
    /// <c>&lt;AppData&gt;/queue.json</c>: the download queue.
    /// </summary>
    string QueueFile { get; }

    /// <summary>
    /// <c>&lt;AppData&gt;/modlists.json</c>: the named mod lists.
    /// </summary>
    string ModListsFile { get; }

    /// <summary>
    /// <c>&lt;AppData&gt;/logs</c>: the default log folder.
    /// </summary>
    string LogsFolder { get; }

    /// <summary>
    /// <c>&lt;AppData&gt;/staging</c>: downloads and extractions before they are swapped into the mods folder.
    /// </summary>
    string StagingFolder { get; }

    /// <summary>
    /// <c>&lt;AppData&gt;/trash</c>: the fallback when the system trash fails.
    /// </summary>
    string TrashFolder { get; }

    /// <summary>
    /// <c>&lt;AppData&gt;/secrets</c>: secrets kept as files (the GitHub token, where the OS has no keyring QMM uses).
    /// </summary>
    string SecretsFolder { get; }

    /// <summary>
    /// <c>&lt;AppData&gt;/github-cache.json</c>: GitHub API answers with their <c>ETag</c>.
    /// </summary>
    string GitHubCacheFile { get; }

    /// <summary>
    /// <c>&lt;AppData&gt;/webview</c>: the Workshop browser profile.
    /// </summary>
    string WebViewFolder { get; }

    /// <summary>
    /// <c>&lt;AppData&gt;/steamcmd</c>: the default SteamCMD folder.
    /// </summary>
    string SteamCmdFolder { get; }

    /// <summary>
    /// <c>&lt;AppData&gt;/workshop.js</c>: an optional copy of the Workshop page script, used instead of the bundled one
    /// when its version is higher.
    /// </summary>
    string WorkshopScriptFile { get; }
}