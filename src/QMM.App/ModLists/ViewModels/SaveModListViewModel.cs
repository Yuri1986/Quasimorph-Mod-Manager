using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using QMM.App.Dialogs.ViewModels;

namespace QMM.App.ModLists.ViewModels;

/// <summary>
/// "Save current mods as a new list": asks for a name that no list has yet. Its result is the trimmed name, or
/// <see langword="null" /> when cancelled.
/// </summary>
public sealed partial class SaveModListViewModel : DialogViewModel<string>
{
    private readonly IReadOnlyCollection<string> _taken;

    /// <param name="taken">The names of the existing lists.</param>
    /// <param name="suggestedName">The name the box starts with.</param>
    public SaveModListViewModel(IReadOnlyCollection<string> taken, string suggestedName)
    {
        ArgumentNullException.ThrowIfNull(taken);
        _taken = taken;
        SaveCommand = new RelayCommand(() => Close(Name.Trim()), () => Error is null);
        CancelCommand = new RelayCommand(() => Close(null));
        Name = suggestedName;
    }

    /// <inheritdoc />
    public override string Title => "Save mod list";

    /// <summary>
    /// The name typed.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Error), nameof(HasError))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string Name { get; set; } = string.Empty;

    /// <summary>
    /// Why the name can't be used, or <see langword="null" />.
    /// </summary>
    public string? Error =>
        string.IsNullOrWhiteSpace(Name) ? "Type a name for the list."
        : _taken.Contains(Name.Trim(), StringComparer.OrdinalIgnoreCase) ? "A list with this name already exists."
        : null;

    /// <summary>
    /// Whether <see cref="Error" /> is shown.
    /// </summary>
    public bool HasError => Error is not null;

    /// <summary>
    /// Saves the list; available while the name is usable.
    /// </summary>
    public IRelayCommand SaveCommand { get; }

    /// <summary>
    /// Saves nothing.
    /// </summary>
    public IRelayCommand CancelCommand { get; }
}