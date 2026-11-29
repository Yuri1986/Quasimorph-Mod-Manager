using QMM.App.Dialogs.Abstractions;
using QMM.App.Settings.Abstractions;
using QMM.Core.AppData.Abstractions;

namespace QMM.App.Settings.Services;

/// <summary>
/// <see cref="ISettingsWindowOpener" /> until the Settings window exists (F08 replaces this registration): says where
/// the settings file is instead.
/// </summary>
public sealed class PlaceholderSettingsWindowOpener(IDialogService dialogs, IAppDataPaths paths) : ISettingsWindowOpener
{
    /// <inheritdoc />
    public Task OpenAsync() =>
        dialogs.ShowMessageAsync(
            "Settings",
            "The Settings window isn't built yet. Until then, edit the settings file and restart QMM:"
            + Environment.NewLine + Environment.NewLine + paths.SettingsFile);
}