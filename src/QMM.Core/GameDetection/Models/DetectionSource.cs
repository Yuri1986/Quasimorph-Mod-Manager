namespace QMM.Core.GameDetection.Models;

/// <summary>
/// Where a detected folder came from, so the first-run wizard can tell the user why it was suggested.
/// </summary>
public enum DetectionSource
{
    /// <summary>
    /// The GOG registry key <c>HKLM\SOFTWARE\(WOW6432Node\)GOG.com\Games\1429058266</c>, value <c>path</c>.
    /// </summary>
    GogRegistry,

    /// <summary>
    /// A common install folder, such as <c>&lt;drive&gt;:\GOG Games\Quasimorph</c> or <c>~/GOG Games/Quasimorph</c>.
    /// </summary>
    CommonFolder,

    /// <summary>
    /// The Heroic launcher's GOG library (<c>gog_store/installed.json</c>), native or Flatpak.
    /// </summary>
    HeroicLibrary,

    /// <summary>
    /// The game data folder inside the Wine or Proton prefix that Heroic's per-game config names.
    /// </summary>
    HeroicWinePrefix,

    /// <summary>
    /// The application folders on macOS (<c>/Applications</c>, <c>~/Applications</c>).
    /// </summary>
    ApplicationsFolder,

    /// <summary>
    /// The game data folder Windows builds of Unity use: <c>%USERPROFILE%\AppData\LocalLow\&lt;company&gt;\&lt;product&gt;</c>.
    /// </summary>
    WindowsLocalLow,

    /// <summary>
    /// The game data folder native Linux or macOS builds of Unity use.
    /// </summary>
    UnityNativeDefault,
}