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
    private SteamCmdDownloadViewModel? _steamCmdDownload;

    /// <summary>
    /// Starts every editor from the effective settings. A derived class calls <see cref="Revalidate" /> as the last
    /// step of its constructor, so the first validation (and <see cref="OnRevalidated" />) sees it fully built.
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
        _baseline = services.Settings.CurrentValue.Clone();
        Editors = editors;
        _byKey = editors.ToDictionary(editor => editor.Key);
        Draft = _baseline.Clone();
        foreach (var editor in editors)
        {
            editor.Load(_baseline);
            editor.ValueChanged += (_, _) => Revalidate();
            if (editor is FolderSettingViewModel folder)
            {
                folder.CreateFolderRequested += async (_, _) => await CreateFolderAsync(folder);
            }
        }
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
        var draft = _baseline.Clone();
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
            var derived = draft.Clone();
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

        _steamCmdDownload = download;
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
    /// Called by the opener once the window has closed: stops a SteamCMD download or check that is still running and
    /// completes after the user was told. Never throws.
    /// </summary>
    public Task OnWindowClosedAsync() => _steamCmdDownload?.StopForClosedWindowAsync() ?? Task.CompletedTask;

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
            // The store runs the edit after its own awaits, possibly on a pool thread: read the editors here.
            var writes = changed.Select(editor => editor.CaptureWrite()).ToList();
            await _services.Store.UpdateAsync(file => writes.Aggregate(file, (current, write) => write(current)));
        }
        catch (Exception exception) when (exception is JsonFileException or IOException or UnauthorizedAccessException)
        {
            _logger.LogError(exception, "Couldn't save the settings");
            await _services.Dialogs.ShowErrorAsync("Can't save the settings", exception.Message);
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

    private async Task CreateFolderAsync(FolderSettingViewModel folder)
    {
        var result = _services.FolderCreator.CreateFolder(Draft, folder.Key);
        if (!result.IsValid)
        {
            await _services.Dialogs.ShowErrorAsync(
                "Can't create the folder",
                result.Reason ?? folder.DisplayName);
        }
        else if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Created the {Setting} folder", folder.DisplayName);
        }

        Revalidate();
    }
}