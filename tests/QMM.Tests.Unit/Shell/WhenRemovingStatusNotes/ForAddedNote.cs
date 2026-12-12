using QMM.App.Shell.Services;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.Shell.WhenRemovingStatusNotes;

public class ForAddedNote
{
    [Test]
    public async Task IsRemoved_AndTheOthersStay()
    {
        var notes = new StatusNotes(new ImmediateUiDispatcher());
        notes.Add("a");
        notes.Add("b");

        notes.Remove("a");

        await Assert.That(notes.Notes).IsEquivalentTo(["b"]);
    }
}