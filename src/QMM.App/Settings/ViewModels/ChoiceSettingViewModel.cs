using QMM.App.Settings.Models;
using QMM.Core.Settings.Models;

namespace QMM.App.Settings.ViewModels;

/// <summary>
/// A setting with a fixed set of values, shown as a drop-down, joined buttons or colour swatches. This is what the view
/// binds to; <see cref="EnumChoiceSettingViewModel{TEnum}" /> holds the typed values.
/// </summary>
public abstract class ChoiceSettingViewModel : SettingEditorViewModel
{
    protected ChoiceSettingViewModel(SettingKey key, string displayName, ChoicePresentation presentation)
        : base(key, displayName)
    {
        Presentation = presentation;
    }

    /// <summary>
    /// The values offered.
    /// </summary>
    public abstract IReadOnlyList<ChoiceOption> Options { get; }

    /// <summary>
    /// The value chosen.
    /// </summary>
    public abstract ChoiceOption? SelectedOption { get; set; }

    /// <summary>
    /// How the values are shown.
    /// </summary>
    public ChoicePresentation Presentation { get; }

    /// <summary>
    /// Whether the values are a drop-down.
    /// </summary>
    public bool IsList => Presentation == ChoicePresentation.List;

    /// <summary>
    /// Whether the values are joined buttons.
    /// </summary>
    public bool IsSegmented => Presentation == ChoicePresentation.Segmented;

    /// <summary>
    /// Whether the values are colour swatches.
    /// </summary>
    public bool IsSwatches => Presentation == ChoicePresentation.Swatches;
}