namespace QMM.Tests.E2E.Support.Models;

/// <summary>
/// Where a fake Heroic install keeps its configuration and how its Wine prefix looks (spec "Auto-detection").
/// </summary>
public enum HeroicLayout
{
    /// <summary>
    /// Heroic from a distro package: <c>~/.config/heroic</c>, a plain Wine prefix.
    /// </summary>
    Native,

    /// <summary>
    /// Heroic from Flathub: <c>~/.var/app/com.heroicgameslauncher.hgl/config/heroic</c>, a plain Wine prefix.
    /// </summary>
    Flatpak,

    /// <summary>
    /// Heroic with Proton: <c>~/.config/heroic</c>, the Wine prefix inside <c>pfx/</c> with the user <c>steamuser</c>.
    /// </summary>
    Proton,
}