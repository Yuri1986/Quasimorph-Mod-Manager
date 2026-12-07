using QMM.App.Settings.Models;
using QMM.Core.Settings.Models;

namespace QMM.App.Settings.Abstractions;

/// <summary>
/// Validates a settings form: applies its editors to a draft and shows the draft's results on them.
/// </summary>
public interface ISettingsDraftValidator
{
    /// <summary>
    /// Applies every editor of <paramref name="editors" /> to a copy of <paramref name="baseline" />, shows each one's
    /// parse error or validation result, and shows the folder the mods folder would be derived from as the empty mods
    /// box's hint.
    /// </summary>
    /// <returns>The draft: <paramref name="baseline" /> with every value that parses applied.</returns>
    QmmSettings Validate(QmmSettings baseline, SettingEditorSet editors);
}