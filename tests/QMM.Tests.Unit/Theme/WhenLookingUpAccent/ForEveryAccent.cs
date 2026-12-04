using Avalonia.Media;

using QMM.App.Theme.Services;
using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Theme.WhenLookingUpAccent;

public class ForEveryAccent
{
    private readonly AccentPalette _palette = new();

    public static IEnumerable<AccentSetting> Accents() => Enum.GetValues<AccentSetting>();

    [Test]
    public async Task OrangeIsTheDesignedColour()
    {
        var orange = _palette.Get(AccentSetting.Orange);

        await Assert.That(orange.Dark.Fill).IsEqualTo(Color.Parse("#E8833A"));
        await Assert.That(orange.Light.Fill).IsEqualTo(Color.Parse("#B04E16"));
    }

    [Test]
    [MethodDataSource(nameof(Accents))]
    public async Task LightFill_HasWhiteTextOnIt(AccentSetting accent)
    {
        var colours = _palette.Get(accent);

        await Assert.That(colours.Light.OnFill).IsEqualTo(Colors.White);
        await Assert.That(colours.Light.Text).IsEqualTo(colours.Light.Fill);
    }

    [Test]
    public async Task EveryAccent_HasItsOwnColour()
    {
        var fills = Enum.GetValues<AccentSetting>().Select(accent => _palette.Get(accent).Dark.Fill).Distinct();

        await Assert.That(fills.Count()).IsEqualTo(Enum.GetValues<AccentSetting>().Length);
    }

    [Test]
    public async Task UnknownAccent_FallsBackToOrange()
    {
        await Assert.That(_palette.Get((AccentSetting)42)).IsEqualTo(_palette.Get(AccentSetting.Orange));
    }
}