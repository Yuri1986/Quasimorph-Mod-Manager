using QMM.Core.AppData.Abstractions;
using QMM.Core.AppData.Models;

namespace QMM.Core.AppData.Services;

/// <summary>
/// <see cref="IAppDataPaths" /> rooted at the <c>--app-data</c> folder when one is given, otherwise at the platform
/// default from <see cref="IAppDataLocation" />.
/// </summary>
public sealed class AppDataPaths : IAppDataPaths
{
    public AppDataPaths(AppDataOptions options, IAppDataLocation location)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(location);

        Root = string.IsNullOrWhiteSpace(options.RootOverride)
            ? location.GetDefaultRoot()
            : Path.GetFullPath(options.RootOverride);
    }

    /// <inheritdoc />
    public string Root { get; }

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
    public string UpdateFolder => Path.Combine(Root, "update");

    /// <inheritdoc />
    public string WebViewFolder => Path.Combine(Root, "webview");

    /// <inheritdoc />
    public string SteamCmdFolder => Path.Combine(Root, "steamcmd");

    /// <inheritdoc />
    public string WorkshopScriptFile => Path.Combine(Root, "workshop.js");
}