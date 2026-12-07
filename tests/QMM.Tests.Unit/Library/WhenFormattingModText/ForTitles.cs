using QMM.App.Library.Services;
using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Library.WhenFormattingModText;

public class ForTitles
{
    private readonly LibraryFixture _fixture = new();
    private readonly ModDisplayFormatter _formatter = new(new ModSourceDetector(), TimeProvider.System);

    [Test]
    [Arguments("3348894966 Double Backpack Size", "Double Backpack Size")]
    [Arguments("3348894966", "3348894966")]
    [Arguments("MCM", "MCM")]
    [Arguments("12345 Short id", "12345 Short id")]
    [Arguments("000123456 Name", "Name")]
    public async Task WithoutState_TheFolderNameIsUsedWithoutItsWorkshopId(string folder, string expected)
    {
        var mod = _fixture.Mod(folder, "Mod");

        await Assert.That(_formatter.FormatTitle(mod)).IsEqualTo(expected);
    }

    [Test]
    public async Task WithState_TheRecordedTitleIsUsed()
    {
        var source = new WorkshopModSource(3348894966);
        var state = new ModStateEntry("3348894966", "Double Backpack Size", "Mod", source, null, FakeClock.DefaultStart);
        var mod = _fixture.Mod("3348894966", "Mod", source, state: state);

        await Assert.That(_formatter.FormatTitle(mod)).IsEqualTo("Double Backpack Size");
    }
}