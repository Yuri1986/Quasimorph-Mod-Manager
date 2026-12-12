using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using QMM.App.Dialogs.ViewModels;
using QMM.App.ModLists.Models;
using QMM.Core.ModLists.Models;

namespace QMM.App.ModLists.ViewModels;

/// <summary>
/// Asks for a mod list's name that no other list has yet. Its result is the trimmed name, or <see langword="null" />
/// when cancelled.
/// </summary>
public sealed partial class ModListNameViewModel : DialogViewModel<string>
{
    private readonly IReadOnlyCollection<string> _taken;

    /// <param name="prompt">The dialog's texts.</param>
    /// <param name="taken">The names the new name must not have (ignoring case).</param>
    /// <param name="suggestedName">The name the box starts with.</param>
    public ModListNameViewModel(ModListNamePrompt prompt, IReadOnlyCollection<string> taken, string suggestedName)
    {
        ArgumentNullException.ThrowIfNull(prompt);
        ArgumentNullException.ThrowIfNull(taken);
        Prompt = prompt;
        _taken = taken;
        ConfirmCommand = new RelayCommand(() => Close(Name.Trim()), () => Error is null);
        CancelCommand = new RelayCommand(() => Close(null));
        Name = suggestedName;
    }

    /// <inheritdoc />
    public override string Title => Prompt.Title;

    /// <summary>
    /// The dialog's texts.
    /// </summary>
    public ModListNamePrompt Prompt { get; }

    /// <summary>
    /// The name typed.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Error), nameof(HasError))]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    public partial string Name { get; set; } = string.Empty;

    /// <summary>
    /// Why the name can't be used, or <see langword="null" />.
    /// </summary>
    public string? Error =>
        string.IsNullOrWhiteSpace(Name) ? "Type a name for the list."
        : _taken.Contains(Name.Trim(), ModList.NameComparer) ? "A list with this name already exists."
        : null;

    /// <summary>
    /// Whether <see cref="Error" /> is shown.
    /// </summary>
    public bool HasError => Error is not null;

    /// <summary>
    /// Accepts the name; available while the name is usable.
    /// </summary>
    public IRelayCommand ConfirmCommand { get; }

    /// <summary>
    /// Changes nothing.
    /// </summary>
    public IRelayCommand CancelCommand { get; }
}