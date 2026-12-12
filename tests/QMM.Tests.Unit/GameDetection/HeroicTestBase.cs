using QMM.Platform.Linux.GameDetection.Services;
using QMM.Platform.Linux.Host.Services;

namespace QMM.Tests.Unit.GameDetection;

/// <summary>
/// Heroic's native and Flatpak config folders under the fake home, and a real <see cref="HeroicGogLibrary" />
/// reading them.
/// </summary>
public abstract class HeroicTestBase : LocatorTestBase
{
    protected static readonly string NativeConfig = Path.Combine(Home, ".config", "heroic");

    protected static readonly string FlatpakConfig =
        Path.Combine(Home, ".var", "app", "com.heroicgameslauncher.hgl", "config", "heroic");

    protected static string InstalledJson(string configRoot) => Path.Combine(configRoot, "gog_store", "installed.json");

    protected static string GamesConfigJson(string configRoot) =>
        Path.Combine(configRoot, "GamesConfig", "1429058266.json");

    /// <summary>
    /// The XDG folders read from <see cref="LocatorTestBase.Environment" />.
    /// </summary>
    protected XdgDirectories Xdg => new(Environment);

    protected HeroicGogLibrary CreateHeroic() => new(FileSystem, Xdg, Logger<HeroicGogLibrary>());

    protected LinuxGameLocator CreateGameLocator() => new(FileSystem, Location, CreateHeroic(), Xdg, Logger<LinuxGameLocator>());

    protected LinuxGameDataLocator CreateGameDataLocator() =>
        new(FileSystem, Location, CreateHeroic(), Xdg, Logger<LinuxGameDataLocator>());
}