using QMM.Core;
using QMM.Core.AppData.Abstractions;
using QMM.Core.Host.Abstractions;

namespace QMM.Platform.Windows.AppData.Services;

/// <summary>
/// The default <c>&lt;AppData&gt;</c> on Windows: <c>%LOCALAPPDATA%\QMM</c>.
/// </summary>
public sealed class WindowsAppDataLocation(ISystemEnvironment environment) : IAppDataLocation
{
    /// <inheritdoc />
    public string GetDefaultRoot()
    {
        var localAppData = environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return string.IsNullOrEmpty(localAppData)
            ? throw new InvalidOperationException(
                "The local application data folder is unknown. Start QMM with --app-data <folder>.")
            : Path.Combine(localAppData, ProductInfo.Name);
    }
}