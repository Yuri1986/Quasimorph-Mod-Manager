using CommunityToolkit.Mvvm.ComponentModel;

using QMM.Core.Settings.Models;

namespace QMM.App.Settings.ViewModels;

/// <summary>
/// One setting in the Settings window or the first-run wizard: its value, and its validation status for the draft
/// the form validates live.
/// </summary>
public abstract partial class SettingEditorViewModel : ObservableObject
{
    protected SettingEditorViewModel(SettingKey key, string displayName)
    {
        ArgumentNullException.ThrowIfNull(displayName);
        Key = key;
        DisplayName = displayName;
    }

    /// <summary>
    /// Raised when the user changes the value.
    /// </summary>
    public event EventHandler? ValueChanged;

    /// <summary>
    /// Raised when an edit is complete (the user left the box, or a value was picked rather than typed), so the form
    /// validates at once instead of waiting for typing to pause.
    /// </summary>
    public event EventHandler? EditCommitted;

    /// <summary>
    /// The setting.
    /// </summary>
    public SettingKey Key { get; }

    /// <summary>
    /// The setting's name as shown.
    /// </summary>
    public string DisplayName { get; }

    /// <summary>
    /// The automation ID of the editor; its parts append <c>.Text</c>, <c>.Status</c> and so on.
    /// </summary>
    public string AutomationId => $"Setting.{Key}";

    /// <summary>
    /// Whether the value is valid (it parses and its validator accepts it).
    /// </summary>
    public bool IsValid
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnStatusChanged();
            }
        }
    } = true;

    /// <summary>
    /// Whether the value is valid but needs attention (shown with a warning icon instead of a check).
    /// </summary>
    public virtual bool IsWarning => false;

    /// <summary>
    /// Whether the check icon is shown.
    /// </summary>
    public bool IsOk => IsValid && !IsWarning;

    /// <summary>
    /// Whether the error icon is shown.
    /// </summary>
    public bool IsInvalid => !IsValid;

    /// <summary>
    /// Whether the text can't be parsed (for example letters in a number), which blocks saving.
    /// </summary>
    [ObservableProperty]
    public partial bool HasParseError { get; private set; }

    /// <summary>
    /// Why the value isn't valid, or another note for the user; <see langword="null" /> when there is nothing to say.
    /// </summary>
    public string? Reason
    {
        get;
        protected set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(HasReason));
            }
        }
    }

    /// <summary>
    /// Whether <see cref="Reason" /> is shown.
    /// </summary>
    public bool HasReason => Reason is not null;

    /// <summary>
    /// ✓ valid, ✗ invalid; folder settings add ⚠ when several candidates were found.
    /// </summary>
    public virtual string StatusSymbol => IsValid ? "✓" : "✗";

    /// <summary>
    /// Whether the value differs from the one the form started with.
    /// </summary>
    public abstract bool IsChanged { get; }

    /// <summary>
    /// Whether a change is validated once typing pauses (a text box) rather than at once (a picked value or a switch).
    /// </summary>
    public virtual bool ValidatesOnPause => false;

    /// <summary>
    /// Starts the editor from <paramref name="settings" /> (the effective settings).
    /// </summary>
    public abstract void Load(QmmSettings settings);

    /// <summary>
    /// Puts the value into <paramref name="draft" />.
    /// </summary>
    /// <returns>A reason when the value can't be parsed, else <see langword="null" />.</returns>
    public abstract string? ApplyTo(QmmSettings draft);

    /// <summary>
    /// Captures the current value as an edit that puts it into the content of <c>settings.json</c>. Call it on the UI
    /// thread; the edit reads nothing from the editor, so the settings store may run it on any thread.
    /// </summary>
    public abstract Func<SettingsFile, SettingsFile> CaptureWrite();

    /// <summary>
    /// Shows the validator's result for the draft.
    /// </summary>
    public virtual void ShowValidation(SettingValidationResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        HasParseError = false;
        IsValid = result.IsValid;
        Reason = result.IsValid ? null : result.Reason;
    }

    /// <summary>
    /// Shows that the value can't be parsed.
    /// </summary>
    public void ShowParseError(string reason)
    {
        HasParseError = true;
        IsValid = false;
        Reason = reason;
    }

    /// <summary>
    /// Ends the edit: raises <see cref="EditCommitted" />. The view calls it when the box loses focus or gets Enter.
    /// </summary>
    public void CommitEdit() => EditCommitted?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// Raises <see cref="ValueChanged" />.
    /// </summary>
    protected void OnValueChanged() => ValueChanged?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// Raises <see cref="ObservableObject.PropertyChanged" /> for <see cref="StatusSymbol" />.
    /// </summary>
    protected void OnStatusChanged()
    {
        OnPropertyChanged(nameof(StatusSymbol));
        OnPropertyChanged(nameof(IsWarning));
        OnPropertyChanged(nameof(IsOk));
        OnPropertyChanged(nameof(IsInvalid));
    }
}