using QMM.App.Settings.Models;
using QMM.Core.Settings.Models;

namespace QMM.App.Settings.ViewModels;

/// <summary>
/// An on/off setting, shown as a check box.
/// </summary>
public sealed class ToggleSettingViewModel(SettingKey key, string displayName, ToggleSettingAccessor accessor)
    : SettingEditorViewModel(key, displayName)
{
    private bool _initial;
    private bool _isChecked;

    /// <summary>
    /// Whether the setting is on.
    /// </summary>
    public bool IsChecked
    {
        get => _isChecked;
        set
        {
            if (SetProperty(ref _isChecked, value))
            {
                OnValueChanged();
            }
        }
    }

    /// <inheritdoc />
    public override bool IsChanged => _isChecked != _initial;

    /// <inheritdoc />
    public override void Load(QmmSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _initial = accessor.Read(settings);
        SetProperty(ref _isChecked, _initial, nameof(IsChecked));
    }

    /// <inheritdoc />
    public override string? ApplyTo(QmmSettings draft)
    {
        accessor.Apply(draft, _isChecked);
        return null;
    }

    /// <inheritdoc />
    public override SettingsFile WriteTo(SettingsFile file) => accessor.Write(file, _isChecked);
}