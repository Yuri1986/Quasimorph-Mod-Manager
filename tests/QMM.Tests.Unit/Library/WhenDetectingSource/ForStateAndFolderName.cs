using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Library.WhenDetectingSource;

public class ForStateAndFolderName
{
    private readonly ModSourceDetector _detector = new();

    [Test]
    public async Task StateWins_OverAnIdInTheFolderName()
    {
        var github = new GitHubModSource("owner", "repo", "*.zip", "v1.0", null, false);
        var state = new ModStateEntry("3348894966 Renamed", "Title", "A", github, null, FakeClock.DefaultStart);

        await Assert.That(_detector.Detect("3348894966 Renamed", state)).IsEqualTo(github);
    }

    [Test]
    public async Task WithoutState_AnIdInTheFolderName_IsWorkshop()
    {
        await Assert.That(_detector.Detect("3348894966 Double Backpack Size", null))
            .IsEqualTo(new WorkshopModSource(3348894966));
    }

    [Test]
    public async Task WithoutStateOrId_ItIsManual()
    {
        await Assert.That(_detector.Detect("MCM", null)).IsTypeOf<ManualModSource>();
    }
}