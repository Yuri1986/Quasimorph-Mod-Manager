using QMM.App.Settings.Models;
using QMM.Core.Settings.Models;

namespace QMM.App.Settings.ViewModels;

/// <summary>
/// A setting whose values are an enum: the options carry the values themselves, so nothing is parsed.
/// </summary>
/// <typeparam name="TEnum">The setting's enum.</typeparam>
public sealed class EnumChoiceSettingViewModel<TEnum> : ChoiceSettingViewModel
    where TEnum : struct, Enum
{
    private EnumChoiceOption<TEnum>? _initial;
    private EnumChoiceOption<TEnum>? _selected;

    private readonly ChoiceSettingAccessor<TEnum> _accessor;

    public EnumChoiceSettingViewModel(
        SettingKey key,
        string displayName,
        IReadOnlyList<EnumChoiceOption<TEnum>> choices,
        ChoiceSettingAccessor<TEnum> accessor,
        ChoicePresentation presentation = ChoicePresentation.List)
        : base(key, displayName, presentation)
    {
        ArgumentNullException.ThrowIfNull(choices);
        ArgumentNullException.ThrowIfNull(accessor);
        _accessor = accessor;
        Choices = choices;
    }

    /// <summary>
    /// The values offered, typed.
    /// </summary>
    public IReadOnlyList<EnumChoiceOption<TEnum>> Choices { get; }

    /// <inheritdoc />
    public override IReadOnlyList<ChoiceOption> Options => Choices;

    /// <inheritdoc />
    /// <remarks>An option of another setting counts as no choice.</remarks>
    public override ChoiceOption? SelectedOption
    {
        get => _selected;
        set
        {
            if (SetProperty(ref _selected, value as EnumChoiceOption<TEnum>))
            {
                OnValueChanged();
            }
        }
    }

    /// <summary>
    /// The value chosen, or <see langword="null" /> while none is.
    /// </summary>
    public TEnum? SelectedValue => _selected?.Value;

    /// <inheritdoc />
    public override bool IsChanged => _selected != _initial;

    /// <inheritdoc />
    public override void Load(QmmSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var value = _accessor.Read(settings);
        _initial = Choices.FirstOrDefault(option => EqualityComparer<TEnum>.Default.Equals(option.Value, value));
        SetProperty(ref _selected, _initial, nameof(SelectedOption));
    }

    /// <inheritdoc />
    public override string? ApplyTo(QmmSettings draft)
    {
        if (_selected is null)
        {
            return $"{DisplayName}: choose a value";
        }

        _accessor.Apply(draft, _selected.Value);
        return null;
    }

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