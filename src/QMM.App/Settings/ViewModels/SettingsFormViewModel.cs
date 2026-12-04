using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.ViewModels;
using QMM.App.Settings.Services;
using QMM.App.SteamCmd.ViewModels;
using QMM.Core.Settings.Models;
using QMM.Core.Storage.Exceptions;

namespace QMM.App.Settings.ViewModels;

/// <summary>
/// Base of the Settings window and the first-run wizard: applies every editor to a copy of the effective settings,
/// validates that draft whenever a value changes, and saves only what the user changed.
/// </summary>
public abstract class SettingsFormViewModel<TResult> : DialogViewModel<TResult>
{
    private readonly SettingsFormServices _services;
    private readonly ILogger _logger;
    private readonly QmmSettings _baseline;
    private readonly Dictionary<SettingKey, SettingEditorViewModel> _byKey;

    /// <summary>
    /// Starts every editor from the effective settings and validates them.
    /// </summary>
    protected SettingsFormViewModel(
        IReadOnlyList<SettingEditorViewModel> editors,
        SettingsFormServices services,
        ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(editors);
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(logger);

        _services = services;
        _logger = logger;
        _baseline = Copy(services.Settings.CurrentValue);
        Editors = editors;
        _byKey = editors.ToDictionary(editor => editor.Key);
        Draft = Copy(_baseline);
        foreach (var editor in editors)
        {
            editor.Load(_baseline);
            editor.ValueChanged += (_, _) => Revalidate();
            if (editor is FolderSettingViewModel folder)
            {
                folder.CreateFolderRequested += async (_, _) => await CreateFolderAsync(folder);
            }
        }

        Revalidate();
    }

    /// <summary>
    /// The editors, in the order shown.
    /// </summary>
    public IReadOnlyList<SettingEditorViewModel> Editors { get; }

    /// <summary>
    /// Whether any value differs from the one the form started with.
    /// </summary>
    public bool HasChanges => Editors.Any(editor => editor.IsChanged);

    /// <summary>
    /// Whether every value parses, so the form can be saved.
    /// </summary>
    public bool CanSave => !Editors.Any(editor => editor.HasParseError);

    /// <summary>
    /// The effective settings with every editor's value applied, as last validated.
    /// </summary>
    protected QmmSettings Draft { get; private set; }

    /// <summary>
    /// The editor of <paramref name="key" />.
    /// </summary>
    protected SettingEditorViewModel Editor(SettingKey key) => _byKey[key];

    /// <summary>
    /// Applies every editor to a fresh draft and shows each one's validation result.
    /// </summary>
    protected void Revalidate()
    {
        var draft = Copy(_baseline);
        var parseErrors = new Dictionary<SettingKey, string>();
        foreach (var editor in Editors)
        {
            if (editor.ApplyTo(draft) is { } error)
            {
                parseErrors[editor.Key] = error;
            }
        }

        var keys = Editors.Select(editor => editor.Key).Where(key => !parseErrors.ContainsKey(key)).ToArray();
        var results = keys.Length == 0
            ? []
            : _services.Validation.Validate(draft, keys).ToDictionary(result => result.Key);
        foreach (var editor in Editors)
        {
            if (parseErrors.TryGetValue(editor.Key, out var error))
            {
                editor.ShowParseError(error);
            }
            else
            {
                editor.ShowValidation(results[editor.Key]);
            }
        }

        if (_byKey.TryGetValue(SettingKey.ModsFolder, out var mods) && mods is FolderSettingViewModel modsFolder)
        {
            var derived = Copy(draft);
            derived.ModsFolder = null;
            modsFolder.Placeholder = _services.ModsFolderResolver.Resolve(derived) is { } path
                ? $"Default: {path}"
                : "Default: <game folder>/mods";
        }

        Draft = draft;
        OnPropertyChanged(nameof(HasChanges));
        OnPropertyChanged(nameof(CanSave));
        OnRevalidated();
    }

    /// <summary>
    /// Connects "Download SteamCMD" to the SteamCMD box: it installs into the box's folder, and a successful install
    /// fills an empty box and validates again.
    /// </summary>
    protected void AttachSteamCmdDownload(SteamCmdDownloadViewModel download)
    {
        ArgumentNullException.ThrowIfNull(download);

        var folder = (TextSettingViewModel)Editor(SettingKey.SteamCmdFolder);
        download.Attach(() => folder.Text);
        download.Installed += (_, path) =>
        {
            if (folder.Text.Trim().Length == 0)
            {
                folder.Text = path;
            }

            Revalidate();
        };
    }

    /// <summary>
    /// Called after every validation, for derived state such as whether "Finish" is enabled.
    /// </summary>
    protected virtual void OnRevalidated()
    {
    }

    /// <summary>
    /// Writes the changed values of the editors <paramref name="include" /> accepts to <c>settings.json</c>.
    /// </summary>
    /// <returns><see langword="false" /> when saving failed (the user has been told why).</returns>
    protected async Task<bool> SaveAsync(Func<SettingEditorViewModel, bool> include)
    {
        ArgumentNullException.ThrowIfNull(include);

        var changed = Editors.Where(editor => editor.IsChanged && include(editor)).ToList();
        if (changed.Count == 0)
        {
            return true;
        }

        try
        {
            await _services.Store.UpdateAsync(file => changed.Aggregate(file, (current, editor) => editor.WriteTo(current)));
        }
        catch (Exception exception) when (exception is JsonFileException or IOException or UnauthorizedAccessException)
        {
            _logger.LogError(exception, "Couldn't save the settings");
            await _services.Dialogs.ShowErrorAsync("Can't save the settings", exception.Message, ["Close"]);
            return false;
        }

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Saved settings: {Settings}",
                string.Join(", ", changed.Select(editor => editor.Key)));
        }

        return true;
    }

    private static QmmSettings Copy(QmmSettings settings) => new()
    {
        GameFolder = settings.GameFolder,
        ModsFolder = settings.ModsFolder,
        GameDataFolder = settings.GameDataFolder,
        SteamCmdFolder = settings.SteamCmdFolder,
        GameProcessNames = [.. settings.GameProcessNames],
        LaunchCommand = settings.LaunchCommand,
        ModFolderNaming = settings.ModFolderNaming,
        CheckQmmUpdatesOnStartup = settings.CheckQmmUpdatesOnStartup,
        CheckModUpdatesOnStartup = settings.CheckModUpdatesOnStartup,
        IncludeQmmPreReleases = settings.IncludeQmmPreReleases,
        WorkshopStartPage = settings.WorkshopStartPage,
        Theme = settings.Theme,
        Accent = settings.Accent,
        LogFolder = settings.LogFolder,
        LogFileSizeLimitBytes = settings.LogFileSizeLimitBytes,
        LogRetentionDays = settings.LogRetentionDays,
        LogLevel = settings.LogLevel,
    };

    private async Task CreateFolderAsync(FolderSettingViewModel folder)
    {
        var result = _services.FolderCreator.CreateFolder(Draft, folder.Key);
        if (!result.IsValid)
        {
            await _services.Dialogs.ShowErrorAsync(
                "Can't create the folder",
                result.Reason ?? folder.DisplayName,
                ["Close"]);
        }
        else if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Created the {Setting} folder", folder.DisplayName);
        }

        Revalidate();
    }
}