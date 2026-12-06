using QMM.App.Settings.Models;
using QMM.Core.Settings.Models;

namespace QMM.App.Settings.ViewModels;

/// <summary>
/// An on/off setting, shown as a check box.
/// </summary>
public sealed class ToggleSettingViewModel : SettingEditorViewModel
{
    private bool _initial;
    private bool _isChecked;

    private readonly ToggleSettingAccessor _accessor;

    public ToggleSettingViewModel(SettingKey key, string displayName, ToggleSettingAccessor accessor)
        : base(key, displayName)
    {
        ArgumentNullException.ThrowIfNull(accessor);
        _accessor = accessor;
    }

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
        _initial = _accessor.Read(settings);
        SetProperty(ref _isChecked, _initial, nameof(IsChecked));
    }

    /// <inheritdoc />
    public override string? ApplyTo(QmmSettings draft)
    {
        _accessor.Apply(draft, _isChecked);
        return null;
    }

    /// <inheritdoc />
    public override Func<SettingsFile, SettingsFile> CaptureWrite()
    {
        var accessor = _accessor;
        var isChecked = _isChecked;
        return file => accessor.Write(file, isChecked);
    }
}