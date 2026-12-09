using System.Globalization;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Settings.Abstractions;
using QMM.App.Settings.Models;
using QMM.App.Settings.ViewModels;
using QMM.App.Shell.Abstractions;
using QMM.App.Theme.Abstractions;
using QMM.Core.GameDetection.Abstractions;
using QMM.Core.GameDetection.Models;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Core.Settings.Services;

namespace QMM.App.Settings.Services;

/// <summary>
/// <see cref="ISettingEditorFactory" /> holding the one table that maps each setting to its editor: how it is shown,
/// read, applied to a draft and written to <c>settings.json</c>. An empty text box removes the key from the file, so the
/// default (or the derived value) applies again.
/// </summary>
public sealed class SettingEditorFactory : ISettingEditorFactory
{
    private readonly IFilePickerService _picker;
    private readonly IGameLocator _gameLocator;
    private readonly IGameDataLocator _gameDataLocator;
    private readonly ISettingsValidationService _validation;
    private readonly IAccentPalette _accents;
    private readonly IFolderOpener _folders;

    public SettingEditorFactory(
        IFilePickerService picker,
        IGameLocator gameLocator,
        IGameDataLocator gameDataLocator,
        ISettingsValidationService validation,
        IAccentPalette accents,
        IFolderOpener folders)
    {
        ArgumentNullException.ThrowIfNull(picker);
        ArgumentNullException.ThrowIfNull(gameLocator);
        ArgumentNullException.ThrowIfNull(gameDataLocator);
        ArgumentNullException.ThrowIfNull(validation);
        ArgumentNullException.ThrowIfNull(accents);
        ArgumentNullException.ThrowIfNull(folders);
        _picker = picker;
        _gameLocator = gameLocator;
        _gameDataLocator = gameDataLocator;
        _validation = validation;
        _accents = accents;
        _folders = folders;
    }

    /// <inheritdoc />
    public SettingEditorSet CreateAll()
    {
        var gameFolder = GameFolder();
        var modsFolder = ModsFolder();
        var gameDataFolder = GameDataFolder();
        var steamCmdFolder = SteamCmdFolder();
        var accent = Accent();
        var theme = Theme();
        var logFolder = Folder(
            SettingKey.LogFolder,
            s => s.LogFolder,
            (s, path) => s.LogFolder = path,
            (f, path) => f with { LogFolder = path },
            null);
        SettingEditorViewModel[] all =
        [
            gameFolder,
            modsFolder,
            gameDataFolder,
            steamCmdFolder,
            Number(
                SettingKey.SteamCmdBusyRetries,
                s => s.SteamCmdBusyRetries,
                (s, value) => s.SteamCmdBusyRetries = (int)value,
                (f, value) => f with { SteamCmdBusyRetries = (int)value },
                int.MinValue,
                int.MaxValue),
            Text(
                SettingKey.GameProcessNames,
                s => string.Join(", ", s.GameProcessNames),
                (s, text) => s.GameProcessNames = SplitNames(text),
                (f, text) => f with { GameProcessNames = SplitNames(text) }),
            Text(
                SettingKey.LaunchCommand,
                s => s.LaunchCommand ?? string.Empty,
                (s, text) => s.LaunchCommand = NullIfEmpty(text),
                (f, text) => f with { LaunchCommand = NullIfEmpty(text) }),
            Choice(
                SettingKey.ModFolderNaming,
                [
                    new ChoiceOption(nameof(ModFolderNaming.IdAndTitle), "<id> <Title>"),
                    new ChoiceOption(nameof(ModFolderNaming.IdOnly), "<id>"),
                ],
                s => s.ModFolderNaming.ToString(),
                (s, value) => s.ModFolderNaming = Enum.Parse<ModFolderNaming>(value),
                (f, value) => f with { ModFolderNaming = Enum.Parse<ModFolderNaming>(value) }),
            Toggle(
                SettingKey.CheckQmmUpdatesOnStartup,
                s => s.CheckQmmUpdatesOnStartup,
                (s, on) => s.CheckQmmUpdatesOnStartup = on,
                (f, on) => f with { CheckQmmUpdatesOnStartup = on }),
            Toggle(
                SettingKey.CheckModUpdatesOnStartup,
                s => s.CheckModUpdatesOnStartup,
                (s, on) => s.CheckModUpdatesOnStartup = on,
                (f, on) => f with { CheckModUpdatesOnStartup = on }),
            Choice(
                SettingKey.QmmUpdateChannel,
                [
                    new ChoiceOption(nameof(QmmUpdateChannel.Stable), QmmUpdateChannelLabels.Stable),
                    new ChoiceOption(nameof(QmmUpdateChannel.ReleaseCandidate), QmmUpdateChannelLabels.ReleaseCandidate),
                    new ChoiceOption(nameof(QmmUpdateChannel.Developer), QmmUpdateChannelLabels.Developer),
                ],
                s => s.QmmUpdateChannel.ToString(),
                (s, value) => s.QmmUpdateChannel = Enum.Parse<QmmUpdateChannel>(value),
                (f, value) => f with { QmmUpdateChannel = Enum.Parse<QmmUpdateChannel>(value) }),
            Text(
                SettingKey.WorkshopStartPage,
                s => s.WorkshopStartPage ?? string.Empty,
                (s, text) => s.WorkshopStartPage = NullIfEmpty(text),
                (f, text) => f with { WorkshopStartPage = NullIfEmpty(text) }),
            accent,
            theme,
            logFolder,
            Number(
                SettingKey.LogFileSizeLimitBytes,
                s => s.LogFileSizeLimitBytes,
                (s, value) => s.LogFileSizeLimitBytes = value,
                (f, value) => f with { LogFileSizeLimitBytes = value },
                long.MinValue / LogFileSizeLimitValidator.BytesPerKilobyte,
                long.MaxValue / LogFileSizeLimitValidator.BytesPerKilobyte,
                LogFileSizeLimitValidator.BytesPerKilobyte),
            Number(
                SettingKey.LogRetentionDays,
                s => s.LogRetentionDays,
                (s, value) => s.LogRetentionDays = (int)value,
                (f, value) => f with { LogRetentionDays = (int)value },
                int.MinValue,
                int.MaxValue),
            Choice(
                SettingKey.LogLevel,
                [
                    new ChoiceOption(nameof(LogLevelSetting.Debug), "Full"),
                    new ChoiceOption(nameof(LogLevelSetting.Information), "Basic"),
                    new ChoiceOption(nameof(LogLevelSetting.Warning), "Warnings and errors"),
                    new ChoiceOption(nameof(LogLevelSetting.Error), "Errors only"),
                ],
                s => s.LogLevel.ToString(),
                (s, value) => s.LogLevel = Enum.Parse<LogLevelSetting>(value),
                (f, value) => f with { LogLevel = Enum.Parse<LogLevelSetting>(value) }),
        ];
        return new SettingEditorSet(
            all,
            [gameFolder, modsFolder, gameDataFolder, steamCmdFolder, logFolder],
            gameFolder,
            modsFolder,
            gameDataFolder,
            steamCmdFolder,
            accent,
            theme);
    }

    /// <inheritdoc />
    public SettingEditorSet CreateWizardEditors()
    {
        var gameFolder = GameFolder();
        var modsFolder = ModsFolder();
        var gameDataFolder = GameDataFolder();
        var steamCmdFolder = SteamCmdFolder();
        var accent = Accent();
        var theme = Theme();
        return new SettingEditorSet(
            [gameFolder, modsFolder, gameDataFolder, steamCmdFolder, accent, theme],
            [gameFolder, modsFolder, gameDataFolder, steamCmdFolder],
            gameFolder,
            modsFolder,
            gameDataFolder,
            steamCmdFolder,
            accent,
            theme);
    }

    private static string? NullIfEmpty(string text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private static string[] SplitNames(string text) =>
        [.. text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];

    private ChoiceSettingViewModel Accent() => Choice(
        SettingKey.Accent,
        [.. Enum.GetValues<AccentSetting>().Select(accent =>
            new ChoiceOption(accent.ToString(), accent.ToString(), _accents.Get(accent).Dark.Fill))],
        s => s.Accent.ToString(),
        (s, value) => s.Accent = Enum.Parse<AccentSetting>(value),
        (f, value) => f with { Accent = Enum.Parse<AccentSetting>(value) },
        ChoicePresentation.Swatches);

    private ChoiceSettingViewModel Theme() => Choice(
        SettingKey.Theme,
        [.. Enum.GetNames<ThemeSetting>().Select(name => new ChoiceOption(name, name))],
        s => s.Theme.ToString(),
        (s, value) => s.Theme = Enum.Parse<ThemeSetting>(value),
        (f, value) => f with { Theme = Enum.Parse<ThemeSetting>(value) },
        ChoicePresentation.Segmented);

    private FolderSettingViewModel GameFolder() => Folder(
        SettingKey.GameFolder,
        s => s.GameFolder,
        (s, path) => s.GameFolder = path,
        (f, path) => f with { GameFolder = path },
        _gameLocator.FindAsync);

    private FolderSettingViewModel ModsFolder() => Folder(
        SettingKey.ModsFolder,
        s => s.ModsFolder,
        (s, path) => s.ModsFolder = path,
        (f, path) => f with { ModsFolder = path },
        null);

    private FolderSettingViewModel GameDataFolder() => Folder(
        SettingKey.GameDataFolder,
        s => s.GameDataFolder,
        (s, path) => s.GameDataFolder = path,
        (f, path) => f with { GameDataFolder = path },
        _gameDataLocator.FindAsync);

    private FolderSettingViewModel SteamCmdFolder() => Folder(
        SettingKey.SteamCmdFolder,
        s => s.SteamCmdFolder,
        (s, path) => s.SteamCmdFolder = path,
        (f, path) => f with { SteamCmdFolder = path },
        null);

    private FolderSettingViewModel Folder(
        SettingKey key,
        Func<QmmSettings, string?> read,
        Action<QmmSettings, string?> apply,
        Func<SettingsFile, string?, SettingsFile> write,
        Func<CancellationToken, Task<IReadOnlyList<DetectedFolder>>>? detector) =>
        new(
            key,
            _validation.GetDisplayName(key),
            new TextSettingAccessor(
                s => read(s) ?? string.Empty,
                (s, text) =>
                {
                    apply(s, NullIfEmpty(text));
                    return null;
                },
                (f, text) => write(f, NullIfEmpty(text))),
            _picker,
            _folders,
            detector);

    private TextSettingViewModel Text(
        SettingKey key,
        Func<QmmSettings, string> read,
        Action<QmmSettings, string> apply,
        Func<SettingsFile, string, SettingsFile> write) =>
        new(
            key,
            _validation.GetDisplayName(key),
            new TextSettingAccessor(
                read,
                (s, text) =>
                {
                    apply(s, text);
                    return null;
                },
                write));

    // A number shown and typed in a larger unit than it is stored in (kB for bytes) passes scale, the stored units per
    // shown unit; minimum and maximum are in shown units. A stored value that isn't a whole multiple shows rounded down.
    private TextSettingViewModel Number(
        SettingKey key,
        Func<QmmSettings, long> read,
        Action<QmmSettings, long> apply,
        Func<SettingsFile, long, SettingsFile> write,
        long minimum = long.MinValue,
        long maximum = long.MaxValue,
        long scale = 1)
    {
        var displayName = _validation.GetDisplayName(key);
        bool TryParse(string text, out long value) =>
            long.TryParse(text.Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value)
            && value >= minimum
            && value <= maximum;

        return new TextSettingViewModel(
            key,
            displayName,
            new TextSettingAccessor(
                s => (read(s) / scale).ToString(CultureInfo.InvariantCulture),
                (s, text) =>
                {
                    if (!TryParse(text, out var value))
                    {
                        return $"{displayName}: enter a whole number";
                    }

                    apply(s, value * scale);
                    return null;
                },
                (f, text) => TryParse(text, out var value) ? write(f, value * scale) : f));
    }

    private ChoiceSettingViewModel Choice(
        SettingKey key,
        IReadOnlyList<ChoiceOption> options,
        Func<QmmSettings, string> read,
        Action<QmmSettings, string> apply,
        Func<SettingsFile, string, SettingsFile> write,
        ChoicePresentation presentation = ChoicePresentation.List) =>
        new(
            key,
            _validation.GetDisplayName(key),
            options,
            new TextSettingAccessor(
                read,
                (s, value) =>
                {
                    apply(s, value);
                    return null;
                },
                write),
            presentation);

    private ToggleSettingViewModel Toggle(
        SettingKey key,
        Func<QmmSettings, bool> read,
        Action<QmmSettings, bool> apply,
        Func<SettingsFile, bool, SettingsFile> write) =>
        new(key, _validation.GetDisplayName(key), new ToggleSettingAccessor(read, apply, write));
}