using System.Globalization;

using CommunityToolkit.Mvvm.Input;

using QMM.Core.ModLists.Models;

namespace QMM.App.ModLists.ViewModels;

/// <summary>
/// One list in the Mod list ▾ menu.
/// </summary>
public sealed class ModListItemViewModel
{
    private readonly ModList _list;

    public ModListItemViewModel(ModList list, bool isCurrent, IAsyncRelayCommand<ModListItemViewModel> load)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(load);
        _list = list;
        IsCurrent = isCurrent;
        LoadCommand = load;
    }

    /// <summary>
    /// The list's name.
    /// </summary>
    public string Name => _list.Name;

    /// <summary>
    /// "5 mods".
    /// </summary>
    public string CountText => _list.Mods.Count == 1
        ? "1 mod"
        : string.Create(CultureInfo.CurrentCulture, $"{_list.Mods.Count} mods");

    /// <summary>
    /// Whether this is the list Save writes to (shown with a check mark).
    /// </summary>
    public bool IsCurrent { get; }

    /// <summary>
    /// The item's AutomationId.
    /// </summary>
    public string AutomationId => $"ModList.Load.{_list.Name}";

    /// <summary>
    /// Loads the list.
    /// </summary>
    public IAsyncRelayCommand<ModListItemViewModel> LoadCommand { get; }
}