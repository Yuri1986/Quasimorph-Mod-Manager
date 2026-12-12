using System.IO.Abstractions;

using QMM.Core.AppData.Abstractions;
using QMM.Core.AppData.Models;
using QMM.Core.Storage.Abstractions;

namespace QMM.Core.AppData.Services;

/// <summary>
/// <see cref="IAppDataPaths" /> rooted at the <c>--app-data</c> folder when one is given, otherwise at the platform
/// default from <see cref="IAppDataLocation" />. A relative <c>--app-data</c> folder is made absolute through
/// <see cref="IFileSystem.Path" />, against the current folder.
/// </summary>
public sealed class AppDataPaths : IAppDataPaths
{
    private readonly IFileSystem _fileSystem;

    public AppDataPaths(IFileSystem fileSystem, AppDataOptions options, IAppDataLocation location, IPathContainment containment)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(location);
        ArgumentNullException.ThrowIfNull(containment);
        _fileSystem = fileSystem;

        if (string.IsNullOrWhiteSpace(options.RootOverride))
        {
            Root = location.GetDefaultRoot();
            DefaultRoot = Root;
        }
        else
        {
            Root = fileSystem.Path.GetFullPath(options.RootOverride);
            DefaultRoot = IsDefault(Root, location, containment) ? Root : null;
        }
    }

    /// <inheritdoc />
    public string Root { get; }

    /// <inheritdoc />
    public string? DefaultRoot { get; }

    /// <inheritdoc />
    public string SettingsFile => _fileSystem.Path.Combine(Root, "settings.json");

    /// <inheritdoc />
    public string StateFile => _fileSystem.Path.Combine(Root, "state.json");

    /// <inheritdoc />
    public string QueueFile => _fileSystem.Path.Combine(Root, "queue.json");

    /// <inheritdoc />
    public string ModListsFile => _fileSystem.Path.Combine(Root, "modlists.json");

    /// <inheritdoc />
    public string LogsFolder => _fileSystem.Path.Combine(Root, "logs");

    /// <inheritdoc />
    public string StagingFolder => _fileSystem.Path.Combine(Root, "staging");

    /// <inheritdoc />
    public string TrashFolder => _fileSystem.Path.Combine(Root, "trash");

    /// <inheritdoc />
    public string SecretsFolder => _fileSystem.Path.Combine(Root, "secrets");

    /// <inheritdoc />
    public string GitHubCacheFile => _fileSystem.Path.Combine(Root, "github-cache.json");

    /// <inheritdoc />
    public string WebViewFolder => _fileSystem.Path.Combine(Root, "webview");

    /// <inheritdoc />
    public string SteamCmdFolder => _fileSystem.Path.Combine(Root, "steamcmd");

    /// <inheritdoc />
    public string WorkshopScriptFile => _fileSystem.Path.Combine(Root, "workshop.js");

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