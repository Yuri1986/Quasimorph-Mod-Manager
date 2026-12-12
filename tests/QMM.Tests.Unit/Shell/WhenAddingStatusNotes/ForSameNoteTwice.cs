using QMM.App.Shell.Services;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.Shell.WhenAddingStatusNotes;

public class ForSameNoteTwice
{
    [Test]
    public async Task ShowsItOnce()
    {
        var notes = new StatusNotes(new ImmediateUiDispatcher());

        notes.Add("Couldn't check for updates: offline");
        notes.Add("Couldn't check for updates: offline");

        await Assert.That(notes.Notes).IsEquivalentTo(["Couldn't check for updates: offline"]);
    }
}