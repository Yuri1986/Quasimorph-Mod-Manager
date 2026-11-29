using QMM.Core;
using QMM.Core.AppData.Abstractions;
using QMM.Core.Host.Abstractions;

namespace QMM.Platform.MacOS.AppData.Services;

/// <summary>
/// The default <c>&lt;AppData&gt;</c> on macOS: <c>~/Library/Application Support/QMM</c>.
/// </summary>
public sealed class MacOSAppDataLocation(ISystemEnvironment environment) : IAppDataLocation
{
    /// <inheritdoc />
    public string GetDefaultRoot()
    {
        var home = environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return string.IsNullOrEmpty(home)
            ? throw new InvalidOperationException("The home folder is unknown. Start QMM with --app-data <folder>.")
            : Path.Combine(home, "Library", "Application Support", ProductInfo.Name);
    }
}