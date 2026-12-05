using QMM.App.Settings.Models;
using QMM.Core.Settings.Models;

namespace QMM.App.Settings.ViewModels;

/// <summary>
/// A setting with a fixed set of values, shown as a drop-down, joined buttons or colour swatches.
/// </summary>
public sealed class ChoiceSettingViewModel(
    SettingKey key,
    string displayName,
    IReadOnlyList<ChoiceOption> options,
    TextSettingAccessor accessor,
    ChoicePresentation presentation = ChoicePresentation.List) : SettingEditorViewModel(key, displayName)
{
    private ChoiceOption? _initial;
    private ChoiceOption? _selected;

    /// <summary>
    /// The values offered.
    /// </summary>
    public IReadOnlyList<ChoiceOption> Options { get; } = options;

    /// <summary>
    /// How the values are shown.
    /// </summary>
    public ChoicePresentation Presentation { get; } = presentation;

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

    /// <summary>
    /// The value chosen.
    /// </summary>
    public ChoiceOption? SelectedOption
    {
        get => _selected;
        set
        {
            if (SetProperty(ref _selected, value))
            {
                OnValueChanged();
            }
        }
    }

    /// <inheritdoc />
    public override bool IsChanged => _selected != _initial;

    /// <inheritdoc />
    public override void Load(QmmSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var value = accessor.Read(settings);
        _initial = Options.FirstOrDefault(option => option.Value == value);
        SetProperty(ref _selected, _initial, nameof(SelectedOption));
    }

    /// <inheritdoc />
    public override string? ApplyTo(QmmSettings draft) =>
        _selected is null ? $"{DisplayName}: choose a value" : accessor.Apply(draft, _selected.Value);

    /// <inheritdoc />
    public override SettingsFile WriteTo(SettingsFile file) =>
        _selected is null ? file : accessor.Write(file, _selected.Value);
}