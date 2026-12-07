using QMM.App.Settings.Abstractions;
using QMM.App.Settings.Models;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.App.Settings.Services;

/// <summary>
/// <see cref="ISettingsDraftValidator" /> over the settings validators.
/// </summary>
public sealed class SettingsDraftValidator : ISettingsDraftValidator
{
    private readonly ISettingsValidationService _validation;
    private readonly IModsFolderResolver _modsFolderResolver;

    public SettingsDraftValidator(ISettingsValidationService validation, IModsFolderResolver modsFolderResolver)
    {
        ArgumentNullException.ThrowIfNull(validation);
        ArgumentNullException.ThrowIfNull(modsFolderResolver);
        _validation = validation;
        _modsFolderResolver = modsFolderResolver;
    }

    /// <inheritdoc />
    public QmmSettings Validate(QmmSettings baseline, SettingEditorSet editors)
    {
        ArgumentNullException.ThrowIfNull(baseline);
        ArgumentNullException.ThrowIfNull(editors);

        var draft = baseline.Clone();
        var parseErrors = new Dictionary<SettingKey, string>();
        foreach (var editor in editors.All)
        {
            if (editor.ApplyTo(draft) is { } error)
            {
                parseErrors[editor.Key] = error;
            }
        }

        var keys = editors.All.Select(editor => editor.Key).Where(key => !parseErrors.ContainsKey(key)).ToArray();
        var results = keys.Length == 0
            ? []
            : _validation.Validate(draft, keys).ToDictionary(result => result.Key);
        foreach (var editor in editors.All)
        {
            if (parseErrors.TryGetValue(editor.Key, out var error))
            {
                editor.ShowParseError(error);
            }
            else
            {
                editor.ShowValidation(results[editor.Key]);
            }
        }

        var derived = draft.Clone();
        derived.ModsFolder = null;
        editors.ModsFolder.Placeholder = _modsFolderResolver.Resolve(derived) is { } path
            ? $"Default: {path}"
            : "Default: <game folder>/mods";
        return draft;
    }
}