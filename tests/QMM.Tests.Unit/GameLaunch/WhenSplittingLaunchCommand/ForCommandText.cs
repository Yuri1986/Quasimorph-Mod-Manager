using QMM.Core.GameLaunch.Services;

namespace QMM.Tests.Unit.GameLaunch.WhenSplittingLaunchCommand;

public class ForCommandText
{
    private readonly LaunchCommandParser _parser = new();

    [Test]
    public async Task SpacesSeparateTheParts()
    {
        var parts = _parser.Split("  flatpak run  com.heroicgameslauncher.hgl ");

        await Assert.That(parts).IsEquivalentTo(["flatpak", "run", "com.heroicgameslauncher.hgl"]);
    }

    [Test]
    public async Task QuotesGroupAPartWithSpaces()
    {
        var parts = _parser.Split(@"""C:\Games\My Quasimorph\Quasimorph.exe"" -screen-fullscreen 0");

        await Assert.That(parts).IsEquivalentTo([@"C:\Games\My Quasimorph\Quasimorph.exe", "-screen-fullscreen", "0"]);
    }

    [Test]
    public async Task EmptyQuotesAreAnEmptyArgument()
    {
        var parts = _parser.Split("wine \"\" game.exe");

        await Assert.That(parts).IsEquivalentTo(["wine", string.Empty, "game.exe"]);
    }

    [Test]
    public async Task AnUnclosedQuoteIsRefused() =>
        await Assert.That(() => _parser.Split("\"wine game.exe")).Throws<FormatException>();

    [Test]
    public async Task ACommandWithoutProgramIsRefused() =>
        await Assert.That(() => _parser.Split("   ")).Throws<FormatException>();
}