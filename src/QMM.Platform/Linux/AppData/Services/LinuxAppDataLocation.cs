using QMM.Core.AppData.Abstractions;
using QMM.Core.Host.Abstractions;

namespace QMM.Platform.Linux.AppData.Services;

/// <summary>
/// The default <c>&lt;AppData&gt;</c> on Linux: <c>$XDG_DATA_HOME/quasimorph-mod-manager</c>, or
/// <c>~/.local/share/quasimorph-mod-manager</c> when <c>XDG_DATA_HOME</c> is unset, empty or relative (the XDG Base
/// Directory spec says to ignore relative values).
/// </summary>
public sealed class LinuxAppDataLocation(ISystemEnvironment environment) : IAppDataLocation
{
    private const string FolderName = "quasimorph-mod-manager";

    /// <inheritdoc />
    public string GetDefaultRoot()
    {
        var dataHome = environment.GetEnvironmentVariable("XDG_DATA_HOME");
        if (!string.IsNullOrEmpty(dataHome) && Path.IsPathFullyQualified(dataHome))
        {
            return Path.Combine(dataHome, FolderName);
        }

        var home = environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return string.IsNullOrEmpty(home)
            ? throw new InvalidOperationException(
                "Neither XDG_DATA_HOME nor the home folder is set. Start QMM with --app-data <folder>.")
            : Path.Combine(home, ".local", "share", FolderName);
    }
}