using Microsoft.Extensions.Options;

using QMM.App.Dialogs.ViewModels;
using QMM.App.Settings.Abstractions;
using QMM.App.Settings.Models;
using QMM.App.SteamCmd.ViewModels;
using QMM.App.Threading.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.App.Settings.ViewModels;

/// <summary>
/// Base of the Settings window and the first-run wizard: applies every editor to a copy of the effective settings,
/// validates that draft whenever a value changes (<see cref="ISettingsDraftValidator" />), and saves only what the user
/// changed (<see cref="ISettingsFormSaver" />). The validators touch the file system, so typing in a text box validates
/// once typing pauses (<see cref="ValidationDelay" />); a picked value, leaving the box or pressing Enter in it, and every
/// action that reads the result (saving, "Create folder", Open, moving between wizard steps) validate at once. Its
/// opener creates it, and disposes it once the window has closed, which removes its event handlers.
/// </summary>
public abstract class SettingsFormViewModel<TResult> : DialogViewModel<TResult>, IDisposable
{
    /// <summary>
    /// How long typing must pause before the form validates.
    /// </summary>
    private static readonly TimeSpan ValidationDelay = TimeSpan.FromMilliseconds(250);

    private readonly ISettingsDraftValidator _validator;
    private readonly ISettingsFormSaver _saver;
    private readonly IFormFolderCreator _folderCreator;
    private readonly IDebouncer _debouncer;
    private readonly QmmSettings _baseline;
    private readonly Dictionary<SettingKey, SettingEditorViewModel> _byKey;
    private SteamCmdDownloadViewModel? _steamCmdDownload;

    /// <summary>
    /// Starts every editor from the effective settings. A derived class calls <see cref="Revalidate" /> as the last
    /// step of its constructor, so the first validation (and <see cref="OnRevalidated" />) sees it fully built.
    /// </summary>
    /// <param name="editors">The form's editors.</param>
    /// <param name="settings">The effective settings the form starts from.</param>
    /// <param name="validator">Validates the draft.</param>
    /// <param name="saver">Saves the changes.</param>
    /// <param name="folderCreator">"Create folder".</param>
    /// <param name="debouncer">The form's own debouncer, which validates once typing pauses.</param>
    protected SettingsFormViewModel(
        SettingEditorSet editors,
        IOptionsMonitor<QmmSettings> settings,
        ISettingsDraftValidator validator,
        ISettingsFormSaver saver,
        IFormFolderCreator folderCreator,
        IDebouncer debouncer)
    {
        ArgumentNullException.ThrowIfNull(editors);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(validator);
        ArgumentNullException.ThrowIfNull(saver);
        ArgumentNullException.ThrowIfNull(folderCreator);
        ArgumentNullException.ThrowIfNull(debouncer);

        _validator = validator;
        _saver = saver;
        _folderCreator = folderCreator;
        _debouncer = debouncer;
        _baseline = settings.CurrentValue.Clone();
        EditorSet = editors;
        Editors = editors.All;
        _byKey = Editors.ToDictionary(editor => editor.Key);
        Draft = _baseline.Clone();
        foreach (var editor in Editors)
        {
            editor.Load(_baseline);
            editor.ValueChanged += OnEditorValueChanged;
            editor.EditCommitted += OnEditCommitted;
        }

        foreach (var folder in editors.Folders)
        {
            folder.CreateFolderRequested += OnCreateFolderRequested;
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
    /// The editors with typed access to the ones a form handles by name.
    /// </summary>
    protected SettingEditorSet EditorSet { get; }

    /// <summary>
    /// The effective settings with every editor's value applied, as last validated.
    /// </summary>
    protected QmmSettings Draft { get; private set; }

    /// <summary>
    /// The editor of <paramref name="key" />.
    /// </summary>
    protected SettingEditorViewModel Editor(SettingKey key) => _byKey[key];

    /// <summary>
    /// Applies every editor to a fresh draft and shows each one's validation result. Drops a validation still waiting
    /// for typing to pause, which this one replaces.
    /// </summary>
    protected void Revalidate()
    {
        _debouncer.Cancel();
        Draft = _validator.Validate(_baseline, EditorSet);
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
        var folder = EditorSet.SteamCmdFolder;
        download.Attach(() => folder.Text);
        download.Installed += OnSteamCmdInstalled;
    }

    /// <summary>
    /// Runs the validation still waiting for typing to pause, if any, so what follows sees the current values.
    /// </summary>
    protected void FlushValidation() => _debouncer.Flush();

    /// <summary>
    /// Called by the opener once the window has closed: drops a validation still waiting for typing to pause, stops a
    /// SteamCMD download or check that is still running and completes after the user was told. Never throws.
    /// </summary>
    public Task OnWindowClosedAsync()
    {
        _debouncer.Cancel();
        return _steamCmdDownload?.StopForClosedWindowAsync() ?? Task.CompletedTask;
    }

    /// <summary>
    /// Removes the form's event handlers from its editors and parts. Called by the opener once the window has closed.
    /// </summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Removes the event handlers; a derived class removes its own and calls the base.
    /// </summary>
    /// <param name="disposing">Whether <see cref="Dispose()" /> called it (always, as no finalizer exists).</param>
    protected virtual void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        foreach (var editor in Editors)
        {
            editor.ValueChanged -= OnEditorValueChanged;
            editor.EditCommitted -= OnEditCommitted;
        }

        foreach (var folder in EditorSet.Folders)
        {
            folder.CreateFolderRequested -= OnCreateFolderRequested;
        }

        _steamCmdDownload?.Installed -= OnSteamCmdInstalled;
    }

    /// <summary>
    /// Called after every validation, for derived state such as whether "Finish" is enabled.
    /// </summary>
    protected virtual void OnRevalidated()
    {
    }

    /// <summary>
    /// Called when a value is typed, before it is validated, for state that doesn't depend on validation (such as how
    /// many values changed).
    /// </summary>
    protected virtual void OnValuesChanged()
    {
    }

    /// <summary>
    /// Writes the changed values of the editors <paramref name="include" /> accepts to <c>settings.json</c>.
    /// </summary>
    /// <returns><see langword="false" /> when saving failed (the user has been told why).</returns>
    protected Task<bool> SaveAsync(Func<SettingEditorViewModel, bool> include)
    {
        ArgumentNullException.ThrowIfNull(include);
        FlushValidation();
        return _saver.SaveAsync([.. Editors.Where(editor => editor.IsChanged && include(editor))]);
    }

    // Text boxes validate once typing pauses; a choice or a switch at once.
    private void OnEditorValueChanged(object? sender, EventArgs e)
    {
        if (sender is SettingEditorViewModel { ValidatesOnPause: true })
        {
            _debouncer.Schedule(ValidationDelay, Revalidate);
            OnPropertyChanged(nameof(HasChanges));
            OnValuesChanged();
        }
        else
        {
            Revalidate();
        }
    }

    private void OnEditCommitted(object? sender, EventArgs e) => FlushValidation();

    // A successful install fills an empty SteamCMD box and validates again.
    private void OnSteamCmdInstalled(object? sender, string path)
    {
        var folder = EditorSet.SteamCmdFolder;
        if (folder.Text.Trim().Length == 0)
        {
            folder.Text = path;
        }

        Revalidate();
    }

    // An event handler, so async void; the folder creator throws nothing but a cancellation (review PA-A3), which no
    // dialog it shows raises today (they take no token). Removed in Dispose.
    private async void OnCreateFolderRequested(object? sender, EventArgs e)
    {
        if (sender is FolderSettingViewModel folder)
        {
            await CreateFolderAsync(folder);
        }
    }

    // The offer may still be waiting for typing to pause: validate first, so a folder that is no longer offered (the
    // box changed since) isn't created.
    private async Task CreateFolderAsync(FolderSettingViewModel folder)
    {
        FlushValidation();
        if (!folder.CanCreateFolder)
        {
            return;
        }

        await _folderCreator.CreateAsync(Draft, folder);
        Revalidate();
    }
}