using QMM.App.Theme.Models;
using QMM.Core.Settings.Models;

namespace QMM.App.Theme.Abstractions;

/// <summary>
/// Applies the theme variant and the accent colours to the running app.
/// </summary>
public interface IAppearance
{
    /// <summary>
    /// Switches to <paramref name="theme" /> and paints the accent brushes in <paramref name="accent" />. Call it on the UI
    /// thread.
    /// </summary>
    void Apply(ThemeSetting theme, AccentPair accent);
}