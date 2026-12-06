using QMM.App.Dialogs.Abstractions;
using QMM.App.Import.Abstractions;
using QMM.App.Import.ViewModels;
using QMM.Core.Import.Models;

namespace QMM.App.Import.Services;

/// <summary>
/// <see cref="IModRootSelector" /> that shows <see cref="ModRootPickerViewModel" /> when there are several mods.
/// </summary>
public sealed class DialogModRootSelector : IModRootSelector
{
    private readonly IDialogService _dialogs;

    public DialogModRootSelector(IDialogService dialogs)
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        _dialogs = dialogs;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<FoundModRoot>> SelectAsync(ImportPackage package)
    {
        ArgumentNullException.ThrowIfNull(package);
        return package.Roots.Count == 1
            ? package.Roots
            : await _dialogs.ShowDialogAsync(new ModRootPickerViewModel(package.Name, package.Roots)) ?? [];
    }
}