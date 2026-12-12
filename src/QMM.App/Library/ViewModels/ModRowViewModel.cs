using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using QMM.App.Library.Abstractions;
using QMM.App.Library.Models;
using QMM.App.ModBackups.Abstractions;
using QMM.App.ModUpdates.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.App.Library.ViewModels;

/// <summary>
/// One installed mod, shown as a row of the Inactive or the Active list and, when selected, in the details panel. Its
/// active state, load position, status and warnings change in place. Its update commands go to
/// <see cref="IModRowUpdates" /> and its Back up to <see cref="IModBackupWorkflow" />; the load-order commands, Remove and
/// the choice of rows to back up go to the library view model through <see cref="IModRowActions" />. Created by
/// <see cref="IModRowFactory" />.
/// </summary>
public sealed partial class ModRowViewModel : ObservableObject
{
    public ModRowViewModel(
        InstalledMod mod,
        string title,
        string source,
        IModRowActions actions,
        IModRowUpdates updates,
        IModBackupWorkflow backup)
    {
        ArgumentNullException.ThrowIfNull(mod);
        ArgumentNullException.ThrowIfNull(actions);
        ArgumentNullException.ThrowIfNull(updates);
        ArgumentNullException.ThrowIfNull(backup);
        Mod = mod;
        Title = title;
        Source = source;
        ToggleActiveCommand = new AsyncRelayCommand(() => actions.ToggleActiveAsync(this));
        MoveUpCommand = new RelayCommand(() => actions.MoveUp(this));
        MoveDownCommand = new RelayCommand(() => actions.MoveDown(this));
        UpdateCommand = new AsyncRelayCommand(() => updates.UpdateAsync(Mod), () => CanUpdate && !AreUpdatesRunning);
        SyncCommand = new AsyncRelayCommand(() => updates.SyncAsync(Mod), () => CanSync && !AreUpdatesRunning);
        PinCommand = new AsyncRelayCommand(() => updates.PinAsync(Mod), () => CanPin && !AreUpdatesRunning);
        UnpinCommand = new AsyncRelayCommand(() => updates.UnpinAsync(Mod), () => CanUnpin && !AreUpdatesRunning);
        BackUpCommand = new AsyncRelayCommand(() => backup.BackUpAsync([.. actions.RowsToBackUp(this).Select(row => row.Mod)]));
        RemoveCommand = new AsyncRelayCommand(() => actions.RemoveAsync(this));
    }

    /// <summary>
    /// The scanned mod.
    /// </summary>
    public InstalledMod Mod { get; }

    /// <summary>
    /// The mod's folder name, which identifies the row.
    /// </summary>
    public string Folder => Mod.Folder;

    /// <summary>
    /// The row's AutomationId: <c>Library.Mod.&lt;folder&gt;</c>.
    /// </summary>
    public string AutomationId => $"Library.Mod.{Mod.Folder}";

    /// <summary>
    /// The title shown: the Workshop or GitHub title, otherwise the folder name.
    /// </summary>
    public string Title { get; }

    /// <summary>
    /// The UniqueModName from the manifest, or "—" without one.
    /// </summary>
    public string UniqueModName => Mod.UniqueModName ?? "—";

    /// <summary>
    /// Whether the mod has a manifest with a UniqueModName, so the game can load it and it can be activated.
    /// </summary>
    public bool CanBeActive => Mod.UniqueModName is not null;

    /// <summary>
    /// Where the mod came from: "Workshop 3348894966", "GitHub owner/repo", "Archive name.zip" or "Manual".
    /// </summary>
    public string Source { get; }

    /// <summary>
    /// Whether the mod came from the Steam Workshop.
    /// </summary>
    public bool IsWorkshop => Mod.Source is WorkshopModSource;

    /// <summary>
    /// Whether the mod came from a GitHub release.
    /// </summary>
    public bool IsGitHub => Mod.Source is GitHubModSource;

    /// <summary>
    /// Whether the mod came from an archive or was installed by hand.
    /// </summary>
    public bool IsLocal => !IsWorkshop && !IsGitHub;

    /// <summary>
    /// Whether the mod is a GitHub or Workshop mod that follows new versions, so it can be pinned to the one it has.
    /// </summary>
    public bool CanPin => Mod.Source is { IsUpdatable: true, IsPinned: false };

    /// <summary>
    /// Whether the mod is a pinned GitHub or Workshop mod, so it can be unpinned.
    /// </summary>
    public bool CanUnpin => Mod.Source.IsPinned;

    /// <summary>
    /// The Pin button's text: "Pin to this release" for a GitHub mod, "Pin this version" for a Workshop mod.
    /// </summary>
    public string PinText => IsWorkshop ? "Pin this version" : "Pin to this release";

    /// <summary>
    /// The Pin button's tooltip.
    /// </summary>
    public string PinToolTip => IsWorkshop
        ? "Keep this copy: updates, Sync and the download queue leave the mod alone until it is unpinned"
        : "Keep this release: update checks skip the mod until it is unpinned";

    /// <summary>
    /// The Unpin button's tooltip.
    /// </summary>
    public string UnpinToolTip => IsWorkshop
        ? "Follow new versions of this Workshop item and check for one now"
        : "Follow new releases of this repository and check for one now";

    /// <summary>
    /// The update status.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanUpdate), nameof(CanSync), nameof(HasPinnedUpdate))]
    [NotifyCanExecuteChangedFor(nameof(UpdateCommand), nameof(SyncCommand))]
    public partial ModStatus Status { get; private set; }

    /// <summary>
    /// Whether an update command (a check, an update or a sync) is running; Update and Sync are disabled until it has
    /// finished. The library sets it.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(UpdateCommand), nameof(SyncCommand), nameof(PinCommand), nameof(UnpinCommand))]
    public partial bool AreUpdatesRunning { get; set; }

    /// <summary>
    /// Whether a newer version can be installed.
    /// </summary>
    public bool CanUpdate => Status == ModStatus.UpdateAvailable;

    /// <summary>
    /// Whether the mod is a pinned Workshop mod with a newer version on the Workshop, shown as a greyed "Update" badge
    /// that offers nothing until the mod is unpinned.
    /// </summary>
    public bool HasPinnedUpdate => Status == ModStatus.PinnedUpdateAvailable;

    /// <summary>
    /// Whether the mod can be synced (a Workshop mod with an unknown baseline).
    /// </summary>
    public bool CanSync => Status == ModStatus.UnknownBaseline;

    /// <summary>
    /// The status in words ("Update available").
    /// </summary>
    [ObservableProperty]
    public partial string StatusText { get; private set; } = string.Empty;

    /// <summary>
    /// The details panel's Status: the update status, after the installed release's tag for a GitHub mod
    /// ("v1.5.5 · Pinned", "v1.5.5 · Update available: v1.6.0", "Pinned · newer version on the Workshop").
    /// </summary>
    [ObservableProperty]
    public partial string DetailsStatusText { get; private set; } = string.Empty;

    /// <summary>
    /// Whether the staged load order loads the mod (it is in the Active list).
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText))]
    public partial bool IsActive { get; private set; }

    /// <summary>
    /// The 1-based place in the staged Active list, or <see langword="null" /> when inactive.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LoadPositionText), nameof(StateText))]
    public partial int? LoadPosition { get; private set; }

    /// <summary>
    /// The load position as text, empty when inactive.
    /// </summary>
    public string LoadPositionText => LoadPosition?.ToString(CultureInfo.CurrentCulture) ?? string.Empty;

    /// <summary>
    /// Where <see cref="LibraryViewModel.Move" /> puts this row when it is dropped on <paramref name="target" />, for
    /// the drop indicator: after the target when dragged down the load order, before it when dragged up, and
    /// <see cref="DropPlacement.None" /> when the drop moves nothing (the row itself, or a row that isn't active).
    /// </summary>
    public DropPlacement DropPlacementOn(ModRowViewModel target)
    {
        ArgumentNullException.ThrowIfNull(target);

        return ReferenceEquals(this, target)
            || Mod.UniqueModName is null
            || target.Mod.UniqueModName is null
            || !IsActive
            || !target.IsActive
            ? DropPlacement.None
            : (LoadPosition ?? 0) < (target.LoadPosition ?? 0)
            ? DropPlacement.After
            : DropPlacement.Before;
    }

    /// <summary>
    /// The details panel's State: "Active, position 3", "Inactive", or why the game can't load it.
    /// </summary>
    public string StateText =>
        !CanBeActive ? "No manifest: the game can't load it"
        : IsActive && LoadPosition is { } position ? $"Active, position {position.ToString(CultureInfo.CurrentCulture)}"
        : IsActive ? "Active"
        : "Inactive";

    /// <summary>
    /// Why the mod failed to load at the last game start, from <c>Player.log</c>, or <see langword="null" />.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Warning), nameof(HasWarning))]
    public partial string? LoadFailure { get; private set; }

    /// <summary>
    /// Whether <c>Player.log</c> reported a load failure for the mod.
    /// </summary>
    public bool HasLoadFailure => LoadFailure is not null;

    /// <summary>
    /// The scan's problems with this mod (duplicates, missing dependencies, a broken manifest), one per line.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Warning), nameof(HasWarning))]
    public partial string? Problems { get; private set; }

    /// <summary>
    /// The warning about a Steam ban of the mod's Workshop item, from the last update check, or <see langword="null" />.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Warning), nameof(HasWarning))]
    public partial string? BanWarning { get; private set; }

    /// <summary>
    /// Whether the mod is one copy of a UniqueModName installed more than once, so "Keep this copy" applies.
    /// </summary>
    [ObservableProperty]
    public partial bool IsDuplicate { get; private set; }

    /// <summary>
    /// The warning shown on the row (as an icon with this tooltip) and in the details panel: a ban first, then the
    /// problems, then the load failure.
    /// </summary>
    public string? Warning => string.Join("\n", new[] { BanWarning, Problems, LoadFailure }.OfType<string>()) is { Length: > 0 } text
        ? text
        : null;

    /// <summary>
    /// Whether there is a warning.
    /// </summary>
    public bool HasWarning => Warning is not null;

    /// <summary>
    /// Whether the mod was installed during this run and hasn't been selected since ("New" badge).
    /// </summary>
    [ObservableProperty]
    public partial bool IsNew { get; set; }

    /// <summary>
    /// The UniqueModNames the mod needs, or "Nothing".
    /// </summary>
    public string Dependencies => Mod.Manifest.Manifest?.Dependencies is { Count: > 0 } dependencies
        ? string.Join(", ", dependencies)
        : "Nothing";

    /// <summary>
    /// Double-click: moves the row to the other list.
    /// </summary>
    public IAsyncRelayCommand ToggleActiveCommand { get; }

    /// <summary>
    /// Moves the active row up in the load order.
    /// </summary>
    public IRelayCommand MoveUpCommand { get; }

    /// <summary>
    /// Moves the active row down in the load order.
    /// </summary>
    public IRelayCommand MoveDownCommand { get; }

    /// <summary>
    /// Installs the newer version.
    /// </summary>
    public IAsyncRelayCommand UpdateCommand { get; }

    /// <summary>
    /// Reinstalls an unknown-baseline Workshop mod.
    /// </summary>
    public IAsyncRelayCommand SyncCommand { get; }

    /// <summary>
    /// Pins the GitHub or Workshop mod to the release or copy it has installed.
    /// </summary>
    public IAsyncRelayCommand PinCommand { get; }

    /// <summary>
    /// Unpins the GitHub or Workshop mod, so updates are offered again.
    /// </summary>
    public IAsyncRelayCommand UnpinCommand { get; }

    /// <summary>
    /// Backs up the mod (with the rest of the selection when it is one of several selected rows).
    /// </summary>
    public IAsyncRelayCommand BackUpCommand { get; }

    /// <summary>
    /// Removes the mod after a confirmation.
    /// </summary>
    public IAsyncRelayCommand RemoveCommand { get; }

    /// <summary>
    /// Sets the place in the Active list (<see langword="null" /> when the mod is inactive, which also sets the staged
    /// active state), the update status and the details panel's Status text.
    /// </summary>
    public void SetLoadState(int? loadPosition, ModStatus status, string statusText, string detailsStatusText)
    {
        IsActive = loadPosition is not null;
        LoadPosition = loadPosition;
        Status = status;
        StatusText = statusText;
        DetailsStatusText = detailsStatusText;
    }

    /// <summary>
    /// Sets the load failure from <c>Player.log</c>.
    /// </summary>
    public void SetLoadFailure(string? loadFailure) => LoadFailure = loadFailure;

    /// <summary>
    /// Sets the warning about a Steam ban, or clears it.
    /// </summary>
    public void SetBanWarning(string? banWarning) => BanWarning = banWarning;

    /// <summary>
    /// Sets the scan's problems with this mod.
    /// </summary>
    public void SetProblems(string? problems, bool isDuplicate)
    {
        Problems = problems;
        IsDuplicate = isDuplicate;
    }
}