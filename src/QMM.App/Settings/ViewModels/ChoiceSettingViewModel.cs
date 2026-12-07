using QMM.App.Settings.Models;
using QMM.Core.Settings.Models;

namespace QMM.App.Settings.ViewModels;

/// <summary>
/// A setting with a fixed set of values, shown as a drop-down, joined buttons or colour swatches.
/// </summary>
public sealed class ChoiceSettingViewModel : SettingEditorViewModel
{
    private ChoiceOption? _initial;
    private ChoiceOption? _selected;

    private readonly TextSettingAccessor _accessor;

    public ChoiceSettingViewModel(
        SettingKey key,
        string displayName,
        IReadOnlyList<ChoiceOption> options,
        TextSettingAccessor accessor,
        ChoicePresentation presentation = ChoicePresentation.List)
        : base(key, displayName)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(accessor);
        _accessor = accessor;
        Options = options;
        Presentation = presentation;
    }

    /// <summary>
    /// The values offered.
    /// </summary>
    public IReadOnlyList<ChoiceOption> Options { get; }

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
        var value = _accessor.Read(settings);
        _initial = Options.FirstOrDefault(option => option.Value == value);
        SetProperty(ref _selected, _initial, nameof(SelectedOption));
    }

    /// <inheritdoc />
    public override string? ApplyTo(QmmSettings draft) =>
        _selected is null ? $"{DisplayName}: choose a value" : _accessor.Apply(draft, _selected.Value);

    /// <inheritdoc />
    public override Func<SettingsFile, SettingsFile> CaptureWrite()
    {
        if (_selected is not { } selected)
        {
            return file => file;
        }

        var accessor = _accessor;
        return file => accessor.Write(file, selected.Value);
    }
}