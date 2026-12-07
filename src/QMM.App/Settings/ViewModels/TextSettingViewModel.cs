using CommunityToolkit.Mvvm.ComponentModel;

using QMM.App.Settings.Models;
using QMM.Core.Settings.Models;

namespace QMM.App.Settings.ViewModels;

/// <summary>
/// A setting edited as text (a name list, a command, a URL, a number).
/// </summary>
public partial class TextSettingViewModel : SettingEditorViewModel
{
    private string _initial = string.Empty;
    private string _text = string.Empty;

    private readonly TextSettingAccessor _accessor;

    public TextSettingViewModel(SettingKey key, string displayName, TextSettingAccessor accessor)
        : base(key, displayName)
    {
        ArgumentNullException.ThrowIfNull(accessor);
        _accessor = accessor;
    }

    /// <summary>
    /// The text in the box.
    /// </summary>
    public string Text
    {
        get => _text;
        set
        {
            if (SetProperty(ref _text, value ?? string.Empty))
            {
                OnTextChanged();
                OnValueChanged();
            }
        }
    }

    /// <summary>
    /// The hint shown while the box is empty, for example the derived default.
    /// </summary>
    [ObservableProperty]
    public partial string? Placeholder { get; set; }

    /// <inheritdoc />
    public override bool ValidatesOnPause => true;

    /// <inheritdoc />
    public override bool IsChanged => !string.Equals(Text, _initial, StringComparison.Ordinal);

    /// <inheritdoc />
    public override void Load(QmmSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _initial = _accessor.Read(settings);
        SetProperty(ref _text, _initial, nameof(Text));
    }

    /// <inheritdoc />
    public override string? ApplyTo(QmmSettings draft) => _accessor.Apply(draft, Text);

    /// <inheritdoc />
    public override Func<SettingsFile, SettingsFile> CaptureWrite()
    {
        var accessor = _accessor;
        var text = Text;
        return file => accessor.Write(file, text);
    }

    /// <summary>
    /// Called when the text changes, before <see cref="SettingEditorViewModel.ValueChanged" /> is raised.
    /// </summary>
    protected virtual void OnTextChanged()
    {
    }
}