namespace QMM.Tests.E2E.Support.Models;

/// <summary>
/// How a fake game install can be found by QMM's auto-detection (spec "Auto-detection").
/// </summary>
public enum DetectableInstall
{
    /// <summary>
    /// Nothing to detect: a fake install in a temp folder that the scenario points QMM at.
    /// </summary>
    None,

    /// <summary>
    /// Windows: GOG's registry key names the game folder, and the game data folder is in <c>LocalLow</c>.
    /// </summary>
    GogRegistry,

    /// <summary>
    /// Linux: Heroic from a distro package (see <see cref="HeroicLayout.Native" />).
    /// </summary>
    HeroicNative,

    /// <summary>
    /// Linux: Heroic from Flathub (see <see cref="HeroicLayout.Flatpak" />).
    /// </summary>
    HeroicFlatpak,

    /// <summary>
    /// Linux: Heroic with a Proton-style prefix (see <see cref="HeroicLayout.Proton" />).
    /// </summary>
    HeroicProton,
}