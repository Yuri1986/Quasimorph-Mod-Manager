using System.ComponentModel;

using CommunityToolkit.Mvvm.Input;

using QMM.App.Dialogs.ViewModels;
using QMM.Core.Import.Models;

namespace QMM.App.Import.ViewModels;

/// <summary>
/// The dialog that lists the mods found in an archive or folder, with checkboxes. Its result is the selected mods;
/// closing it or "Cancel" gives none.
/// </summary>
public sealed class ModRootPickerViewModel : DialogViewModel<IReadOnlyList<FoundModRoot>>
{
    /// <summary>
    /// Creates the dialog for <paramref name="roots" /> found in <paramref name="importName" />.
    /// </summary>
    public ModRootPickerViewModel(string importName, IReadOnlyList<FoundModRoot> roots)
    {
        ArgumentNullException.ThrowIfNull(roots);
        Message = $"{importName} holds {roots.Count} mods. Choose the ones to install.";
        Choices = [.. roots.Select((root, index) => new ModRootChoiceViewModel(root, index))];
        InstallCommand = new RelayCommand(
            () => Close([.. Choices.Where(choice => choice.IsSelected).Select(choice => choice.Root)]),
            () => Choices.Any(choice => choice.IsSelected));
        CancelCommand = new RelayCommand(() => Close(null));
        foreach (var choice in Choices)
        {
            choice.PropertyChanged += OnChoiceChanged;
        }
    }

    /// <inheritdoc />
    public override string Title => "Choose mods to install";

    /// <summary>
    /// What the dialog asks.
    /// </summary>
    public string Message { get; }

    /// <summary>
    /// The mods found, in the import's order.
    /// </summary>
    public IReadOnlyList<ModRootChoiceViewModel> Choices { get; }

    /// <summary>
    /// Installs the selected mods; available while at least one is selected.
    /// </summary>
    public IRelayCommand InstallCommand { get; }

    /// <summary>
    /// Installs nothing.
    /// </summary>
    public IRelayCommand CancelCommand { get; }

    private void OnChoiceChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ModRootChoiceViewModel.IsSelected))
        {
            InstallCommand.NotifyCanExecuteChanged();
        }
    }
}