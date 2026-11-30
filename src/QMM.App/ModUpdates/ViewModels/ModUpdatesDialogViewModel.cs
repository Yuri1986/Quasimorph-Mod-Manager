using System.ComponentModel;
using System.Globalization;

using CommunityToolkit.Mvvm.Input;

using QMM.App.Dialogs.ViewModels;
using QMM.Core.ModUpdates.Models;

namespace QMM.App.ModUpdates.ViewModels;

/// <summary>
/// The update dialog (spec "Mod updates", Startup dialog). Its result is the mods to update: the ticked ones for
/// "Update selected", all of them for "Update all", none for "Not now" or a closed dialog. Nothing is remembered.
/// </summary>
public sealed class ModUpdatesDialogViewModel : DialogViewModel<IReadOnlyList<ModUpdateCandidate>>
{
    /// <summary>
    /// Creates the dialog for <paramref name="items" />.
    /// </summary>
    public ModUpdatesDialogViewModel(IReadOnlyList<ModUpdateItemViewModel> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        Items = items;
        Message = items.Count == 1
            ? "An update is available for 1 mod."
            : string.Create(CultureInfo.CurrentCulture, $"Updates are available for {items.Count} mods.");
        UpdateSelectedCommand = new RelayCommand(
            () => Close([.. Items.Where(item => item.IsSelected).Select(item => item.Update)]),
            () => Items.Any(item => item.IsSelected));
        UpdateAllCommand = new RelayCommand(() => Close([.. Items.Select(item => item.Update)]));
        NotNowCommand = new RelayCommand(() => Close(null));
        foreach (var item in Items)
        {
            item.PropertyChanged += OnItemChanged;
        }
    }

    /// <inheritdoc />
    public override string Title => "Mod updates";

    /// <summary>
    /// The line above the list.
    /// </summary>
    public string Message { get; }

    /// <summary>
    /// The outdated mods.
    /// </summary>
    public IReadOnlyList<ModUpdateItemViewModel> Items { get; }

    /// <summary>
    /// Updates the ticked mods; available while at least one is ticked.
    /// </summary>
    public IRelayCommand UpdateSelectedCommand { get; }

    /// <summary>
    /// Updates every listed mod.
    /// </summary>
    public IRelayCommand UpdateAllCommand { get; }

    /// <summary>
    /// Closes the dialog without updating.
    /// </summary>
    public IRelayCommand NotNowCommand { get; }

    private void OnItemChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ModUpdateItemViewModel.IsSelected))
        {
            UpdateSelectedCommand.NotifyCanExecuteChanged();
        }
    }
}