using QMM.Core.AppData.Abstractions;
using QMM.Core.Host.Abstractions;

namespace QMM.Platform.Windows.AppData.Services;

/// <summary>
/// The default <c>&lt;AppData&gt;</c> on Windows: <c>%LOCALAPPDATA%\QuasimorphModManager</c>. The installer (ADR 0014)
/// puts the app in its own folder, so this folder holds only QMM's data and its uninstaller can offer to delete it.
/// </summary>
public sealed class WindowsAppDataLocation : IAppDataLocation
{
    // Keep in step with DataDir in scripts/installer/windows/QMM.iss.
    private const string FolderName = "QuasimorphModManager";

    private readonly ISystemEnvironment _environment;

    public WindowsAppDataLocation(ISystemEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(environment);
        _environment = environment;
    }

    /// <inheritdoc />
    public StringComparison PathComparison => StringComparison.OrdinalIgnoreCase;

    /// <inheritdoc />
    public string GetDefaultRoot()
    {
        var localAppData = _environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return string.IsNullOrEmpty(localAppData)
            ? throw new InvalidOperationException(
                "The local application data folder is unknown. Start QMM with --app-data <folder>.")
            : Path.Combine(localAppData, FolderName);
    }
}