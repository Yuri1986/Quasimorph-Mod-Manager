using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using QMM.Core.Library.Models;

namespace QMM.App.Library.ViewModels;

/// <summary>
/// One entry of the Inactive list's sort menu: a key with a direction, checked while it is the list's order.
/// </summary>
public sealed partial class InactiveSortOptionViewModel : ObservableObject
{
    public InactiveSortOptionViewModel(ModSortOrder order, string label, IRelayCommand<InactiveSortOptionViewModel> choose)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        ArgumentNullException.ThrowIfNull(choose);
        Order = order;
        Label = label;
        ChooseCommand = choose;
    }

    /// <summary>
    /// The order the entry stands for.
    /// </summary>
    public ModSortOrder Order { get; }

    /// <summary>
    /// The entry's text: "Name, A to Z", "Installed, newest first".
    /// </summary>
    public string Label { get; }

    /// <summary>
    /// The entry's AutomationId: <c>Library.Inactive.Sort.Name.Ascending</c>.
    /// </summary>
    public string AutomationId => $"Library.Inactive.Sort.{Order.Key}.{Order.Direction}";

    /// <summary>
    /// Sorts the list in <see cref="Order" />.
    /// </summary>
    public IRelayCommand<InactiveSortOptionViewModel> ChooseCommand { get; }

    /// <summary>
    /// Whether the list is sorted in <see cref="Order" />.
    /// </summary>
    [ObservableProperty]
    public partial bool IsChecked { get; set; }
}