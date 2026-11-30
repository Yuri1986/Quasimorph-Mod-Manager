using System.Globalization;

using Avalonia.Media.Imaging;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using QMM.App.Library.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.App.Library.ViewModels;

/// <summary>
/// One row of the library list. Its enabled state, load position, status and load failure change in place when the
/// load order is edited; its commands go to the library view model through <see cref="IModRowActions" />.
/// </summary>
public sealed partial class ModRowViewModel : ObservableObject, IDisposable
{
    public ModRowViewModel(InstalledMod mod, string title, string source, Bitmap? thumbnail, IModRowActions actions)
    {
        ArgumentNullException.ThrowIfNull(mod);
        ArgumentNullException.ThrowIfNull(actions);
        Mod = mod;
        Title = title;
        Source = source;
        Thumbnail = thumbnail;
        ToggleEnabledCommand = new AsyncRelayCommand(() => actions.ToggleEnabledAsync(this));
        MoveUpCommand = new AsyncRelayCommand(() => actions.MoveUpAsync(this));
        MoveDownCommand = new AsyncRelayCommand(() => actions.MoveDownAsync(this));
        UpdateCommand = new AsyncRelayCommand(() => actions.UpdateAsync(this), () => CanUpdate);
        SyncCommand = new AsyncRelayCommand(() => actions.SyncAsync(this), () => CanSync);
        RemoveCommand = new AsyncRelayCommand(() => actions.RemoveAsync(this));
    }

    /// <summary>
    /// The scanned mod.
    /// </summary>
    public InstalledMod Mod { get; }

    /// <summary>
    /// The folder name in the mods folder.
    /// </summary>
    public string Folder => Mod.Folder;

    /// <summary>
    /// The row's AutomationId, <c>Library.Mod.&lt;folder&gt;</c>.
    /// </summary>
    public string AutomationId => $"Library.Mod.{Mod.Folder}";

    /// <summary>
    /// The enabled checkbox's AutomationId, <c>Library.Mod.Enabled.&lt;folder&gt;</c>.
    /// </summary>
    public string EnabledAutomationId => $"Library.Mod.Enabled.{Mod.Folder}";

    /// <summary>
    /// The title.
    /// </summary>
    public string Title { get; }

    /// <summary>
    /// The manifest's <c>UniqueModName</c>, or "—" when the manifest is missing or invalid.
    /// </summary>
    public string UniqueModName => Mod.UniqueModName ?? "—";

    /// <summary>
    /// The source with its ID or <c>owner/repo</c>.
    /// </summary>
    public string Source { get; }

    /// <summary>
    /// The status.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanUpdate), nameof(CanSync))]
    [NotifyCanExecuteChangedFor(nameof(UpdateCommand), nameof(SyncCommand))]
    public partial ModStatus Status { get; private set; }

    /// <summary>
    /// Whether the row offers "Update" (a newer version was found).
    /// </summary>
    public bool CanUpdate => Status == ModStatus.UpdateAvailable;

    /// <summary>
    /// Whether the row offers "Sync" (a Workshop mod with an unknown baseline).
    /// </summary>
    public bool CanSync => Status == ModStatus.UnknownBaseline;

    /// <summary>
    /// The Update button's AutomationId, <c>Library.Mod.Update.&lt;folder&gt;</c>.
    /// </summary>
    public string UpdateAutomationId => $"Library.Mod.Update.{Mod.Folder}";

    /// <summary>
    /// The Sync button's AutomationId, <c>Library.Mod.Sync.&lt;folder&gt;</c>.
    /// </summary>
    public string SyncAutomationId => $"Library.Mod.Sync.{Mod.Folder}";

    /// <summary>
    /// The status as text.
    /// </summary>
    [ObservableProperty]
    public partial string StatusText { get; private set; } = string.Empty;

    /// <summary>
    /// Whether the game loads the mod; <see langword="null" /> when the load order is unknown or the mod has no
    /// <c>UniqueModName</c>.
    /// </summary>
    [ObservableProperty]
    public partial bool? IsEnabled { get; private set; }

    /// <summary>
    /// The 1-based position in the game's load order; <see langword="null" /> when the mod isn't in it or the load
    /// order is unknown.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LoadPositionText))]
    public partial int? LoadPosition { get; private set; }

    /// <summary>
    /// The load position as text, "—" when unknown.
    /// </summary>
    public string LoadPositionText => LoadPosition?.ToString(CultureInfo.CurrentCulture) ?? "—";

    /// <summary>
    /// Why the game failed to load the mod at its last launch, from <c>Player.log</c>; <see langword="null" /> when it
    /// didn't.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasLoadFailure))]
    public partial string? LoadFailure { get; private set; }

    /// <summary>
    /// Whether <c>Player.log</c> says the mod failed to load.
    /// </summary>
    public bool HasLoadFailure => LoadFailure is not null;

    /// <summary>
    /// The manifest's dependencies, comma separated.
    /// </summary>
    public string Dependencies => string.Join(", ", Mod.Manifest.Manifest?.Dependencies ?? []);

    /// <summary>
    /// The thumbnail, if the mod has a readable one.
    /// </summary>
    public Bitmap? Thumbnail { get; }

    /// <summary>
    /// The checkbox: enables or disables the mod (guarded).
    /// </summary>
    public IAsyncRelayCommand ToggleEnabledCommand { get; }

    /// <summary>
    /// Moves the mod one place earlier in the load order (guarded).
    /// </summary>
    public IAsyncRelayCommand MoveUpCommand { get; }

    /// <summary>
    /// Moves the mod one place later in the load order (guarded).
    /// </summary>
    public IAsyncRelayCommand MoveDownCommand { get; }

    /// <summary>
    /// Updates the mod (guarded); available while <see cref="CanUpdate" />.
    /// </summary>
    public IAsyncRelayCommand UpdateCommand { get; }

    /// <summary>
    /// Reinstalls the mod so it gets a baseline (guarded); available while <see cref="CanSync" />.
    /// </summary>
    public IAsyncRelayCommand SyncCommand { get; }

    /// <summary>
    /// Sends the mod's folder to the trash and takes it out of the load order (guarded and confirmed).
    /// </summary>
    public IAsyncRelayCommand RemoveCommand { get; }

    /// <summary>
    /// Shows the mod's state in the game's load order.
    /// </summary>
    public void SetLoadState(bool? isEnabled, int? loadPosition, ModStatus status, string statusText)
    {
        IsEnabled = isEnabled;
        LoadPosition = loadPosition;
        Status = status;
        StatusText = statusText;
    }

    /// <summary>
    /// Shows why the mod failed to load, or clears it.
    /// </summary>
    public void SetLoadFailure(string? loadFailure) => LoadFailure = loadFailure;

    /// <summary>
    /// Tells the checkbox the enabled state again, after a click that changed nothing (refused, cancelled or failed).
    /// </summary>
    public void RefreshEnabled() => OnPropertyChanged(nameof(IsEnabled));

    /// <summary>
    /// Releases the thumbnail.
    /// </summary>
    public void Dispose() => Thumbnail?.Dispose();
}