using System.Text.Json;

namespace QMM.Tests.Unit.GameDetection;

/// <summary>
/// Loads the Heroic fixtures (embedded resources, checked against ludusavi's Heroic reader in F25) and fills in their path tokens.
/// </summary>
public sealed class HeroicFixture
{
    public static string Installed(string installPath, string otherPath) =>
        Load("installed.json").Replace("{{INSTALL_PATH}}", Escape(installPath), StringComparison.Ordinal)
            .Replace("{{OTHER_PATH}}", Escape(otherPath), StringComparison.Ordinal);

    public static string InstalledArray(string installPath) =>
        Load("installed-array.json").Replace("{{INSTALL_PATH}}", Escape(installPath), StringComparison.Ordinal);

    public static string GamesConfig(string winePrefix) =>
        Load("games-config.json").Replace("{{WINE_PREFIX}}", Escape(winePrefix), StringComparison.Ordinal);

    public static string Malformed() => Load("malformed.json");

    private static string Escape(string path) => JsonEncodedText.Encode(path).ToString();

    private static string Load(string name)
    {
        using var stream = typeof(HeroicFixture).Assembly.GetManifestResourceStream($"Heroic.{name}")
                           ?? throw new InvalidOperationException($"Missing fixture {name}.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}