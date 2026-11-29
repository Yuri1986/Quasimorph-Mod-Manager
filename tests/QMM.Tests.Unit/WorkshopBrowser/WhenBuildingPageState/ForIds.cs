using QMM.Core.WorkshopBrowser.Models;
using QMM.Core.WorkshopBrowser.Services;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenBuildingPageState;

/// <summary>
/// Spec "In-page badges", C# → JS: <c>window.qmmSetState({installed, queued})</c>.
/// </summary>
public class ForIds
{
    private readonly WorkshopPageStateScript _script = new();

    [Test]
    public async Task TheIds_AreSortedStrings_WithoutRepeats()
    {
        var script = _script.Build(new WorkshopPageState([3776322157, 3732022272, 3776322157], [3842888790]));

        await Assert.That(script).IsEqualTo(
            """if (typeof window.qmmSetState === 'function') { window.qmmSetState({"installed":["3732022272","3776322157"],"queued":["3842888790"]}); }""");
    }

    [Test]
    public async Task AnEmptyState_SendsEmptyLists()
    {
        var script = _script.Build(new WorkshopPageState([], []));

        await Assert.That(script).Contains("""{"installed":[],"queued":[]}""");
    }
}