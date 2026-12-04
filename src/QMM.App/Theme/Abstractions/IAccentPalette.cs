using QMM.App.Theme.Models;
using QMM.Core.Settings.Models;

namespace QMM.App.Theme.Abstractions;

/// <summary>
/// The colours of each Accent setting.
/// </summary>
public interface IAccentPalette
{
    /// <summary>
    /// The colours of <paramref name="accent" /> on both theme variants; an unknown value gets Orange's.
    /// </summary>
    AccentPair Get(AccentSetting accent);
}