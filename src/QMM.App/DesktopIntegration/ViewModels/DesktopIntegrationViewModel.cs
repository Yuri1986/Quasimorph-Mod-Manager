using CommunityToolkit.Mvvm.ComponentModel;

using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.Core.DesktopIntegration.Abstractions;
using QMM.Core.DesktopIntegration.Models;

namespace QMM.App.DesktopIntegration.ViewModels;

/// <summary>
/// The "Add QMM to the application menu" and "Add a desktop shortcut" switches of the first-run wizard and the Settings
/// window (ADR 0014). They show the entries that exist now, read by <see cref="LoadAsync" /> before the form is shown,
/// and change them only when <see cref="ApplyAsync" /> runs. Hidden where QMM manages no entries (Windows, whose
/// installer owns the shortcuts).
/// </summary>
public sealed partial class DesktopIntegrationViewModel : ObservableObject
{
    private readonly IDesktopIntegration _integration;
    private readonly IDialogService _dialogs;
    private readonly ILogger<DesktopIntegrationViewModel> _logger;
    private DesktopIntegrationState _saved = DesktopIntegrationState.None;

    /// <summary>
    /// Creates the switches, both off until <see cref="LoadAsync" /> has read which entries exist.
    /// </summary>
    public DesktopIntegrationViewModel(
        IDesktopIntegration integration,
        IDialogService dialogs,
        ILogger<DesktopIntegrationViewModel> logger)
    {
        ArgumentNullException.ThrowIfNull(integration);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(logger);
        _integration = integration;
        _dialogs = dialogs;
        _logger = logger;
        IsAvailable = integration.IsAvailable;
    }

    /// <summary>
    /// Whether QMM manages the entries here, so the switches are shown.
    /// </summary>
    public bool IsAvailable { get; }

    /// <summary>
    /// "Add QMM to the application menu".
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ChangeCount))]
    public partial bool MenuEntry { get; set; }

    /// <summary>
    /// "Add a desktop shortcut".
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ChangeCount))]
    public partial bool DesktopShortcut { get; set; }

    /// <summary>
    /// How many switches differ from the entries that exist.
    /// </summary>
    public int ChangeCount => (MenuEntry != _saved.MenuEntry ? 1 : 0) + (DesktopShortcut != _saved.DesktopShortcut ? 1 : 0);

    /// <summary>
    /// Reads which entries exist (on the thread pool, as the files may be slow to read) and sets the switches to match.
    /// The form's opener awaits it before showing the form.
    /// </summary>
    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        _saved = await _integration.GetStateAsync(cancellationToken);
        MenuEntry = _saved.MenuEntry;
        DesktopShortcut = _saved.DesktopShortcut;
        OnPropertyChanged(nameof(ChangeCount));
    }

    /// <summary>
    /// The first-run wizard's proposal when QMM has no entries yet: the menu entry, no desktop shortcut. Call it after
    /// <see cref="LoadAsync" />.
    /// </summary>
    public void ProposeDefaults()
    {
        if (_saved == DesktopIntegrationState.None)
        {
            MenuEntry = DesktopIntegrationState.Proposed.MenuEntry;
            DesktopShortcut = DesktopIntegrationState.Proposed.DesktopShortcut;
        }
    }

    /// <summary>
    /// Creates and deletes entries to match the switches.
    /// </summary>
    /// <returns><see langword="false" /> when that failed (the user has been told why).</returns>
    public async Task<bool> ApplyAsync()
    {
        if (!IsAvailable || ChangeCount == 0)
        {
            return true;
        }

        var wanted = new DesktopIntegrationState(MenuEntry, DesktopShortcut);
        try
        {
            await _integration.ApplyAsync(wanted);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(exception, "Couldn't change QMM's desktop entries");
            await _dialogs.ShowErrorAsync("Can't change the desktop entries", exception.Message);
            return false;
        }

        _saved = wanted;
        OnPropertyChanged(nameof(ChangeCount));
        return true;
    }
}