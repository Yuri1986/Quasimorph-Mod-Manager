using CommunityToolkit.Mvvm.ComponentModel;

using QMM.Core.Import.Models;

namespace QMM.App.Import.ViewModels;

/// <summary>
/// One row of the mod picker: a mod found in the import, with its checkbox.
/// </summary>
public sealed partial class ModRootChoiceViewModel : ObservableObject
{
    /// <summary>
    /// Creates the row; a mod with a valid manifest starts selected, one with an invalid manifest can't be selected.
    /// </summary>
    public ModRootChoiceViewModel(FoundModRoot root, int index)
    {
        ArgumentNullException.ThrowIfNull(root);
        Root = root;
        IsSelectable = root.UniqueModName is not null;
        IsSelected = IsSelectable;
        AutomationId = $"ModRootPicker.Choice{index + 1}";
    }

    /// <summary>
    /// The mod.
    /// </summary>
    public FoundModRoot Root { get; }

    /// <summary>
    /// The mod's <c>UniqueModName</c>, or "Invalid manifest".
    /// </summary>
    public string Name => Root.UniqueModName ?? "Invalid manifest";

    /// <summary>
    /// Where the mod is inside the import.
    /// </summary>
    public string RelativePath => Root.RelativePath;

    /// <summary>
    /// Why the mod can't be installed, or empty.
    /// </summary>
    public string Note => Root.Manifest.Error ?? string.Empty;

    /// <summary>
    /// Whether the checkbox can be ticked (the manifest is valid).
    /// </summary>
    public bool IsSelectable { get; }

    /// <summary>
    /// The row's automation ID.
    /// </summary>
    public string AutomationId { get; }

    /// <summary>
    /// Whether the mod will be installed.
    /// </summary>
    [ObservableProperty]
    public partial bool IsSelected { get; set; }
}