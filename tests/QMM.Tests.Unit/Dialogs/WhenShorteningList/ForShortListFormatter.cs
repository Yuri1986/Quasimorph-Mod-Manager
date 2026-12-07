using QMM.App.Dialogs.Services;

namespace QMM.Tests.Unit.Dialogs.WhenShorteningList;

public class ForShortListFormatter
{
    private readonly ShortListFormatter _formatter = new();

    [Test]
    public async Task UpToTen_EveryItemIsNamed()
    {
        var lines = _formatter.Lines([.. Enumerable.Range(1, 10).Select(index => $"Mod{index}")]);

        await Assert.That(lines.Count).IsEqualTo(10);
        await Assert.That(lines[0]).IsEqualTo("• Mod1");
        await Assert.That(lines[^1]).IsEqualTo("• Mod10");
    }

    [Test]
    public async Task MoreThanTen_TheFirstTenAreNamed_ThenHowManyMore()
    {
        var lines = _formatter.Lines([.. Enumerable.Range(1, 13).Select(index => $"Mod{index}")]);

        await Assert.That(lines.Count).IsEqualTo(11);
        await Assert.That(lines[9]).IsEqualTo("• Mod10");
        await Assert.That(lines[^1]).IsEqualTo("• and 3 more");
    }

    [Test]
    public async Task NoItems_GiveNoLines()
    {
        await Assert.That(_formatter.Lines([])).IsEmpty();
    }
}