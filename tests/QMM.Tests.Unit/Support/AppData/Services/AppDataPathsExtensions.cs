using QMM.Core.AppData.Abstractions;

namespace QMM.Tests.Unit.Support.AppData.Services;

/// <summary>
/// Lists every named path of <see cref="IAppDataPaths" />, so tests can check them all at once.
/// </summary>
public static class AppDataPathsExtensions
{
    /// <summary>
    /// Every file and folder path except <see cref="IAppDataPaths.Root" />.
    /// </summary>
    public static IReadOnlyList<string> NamedPaths(this IAppDataPaths paths) =>
    [
        paths.SettingsFile, paths.StateFile, paths.QueueFile, paths.LogsFolder, paths.StagingFolder,
        paths.TrashFolder, paths.SecretsFolder, paths.GitHubCacheFile, paths.WebViewFolder, paths.SteamCmdFolder,
        paths.WorkshopScriptFile,
    ];
}