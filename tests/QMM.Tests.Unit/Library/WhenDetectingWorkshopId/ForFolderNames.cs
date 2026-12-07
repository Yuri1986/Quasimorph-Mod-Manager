using QMM.Core.Library.Services;

namespace QMM.Tests.Unit.Library.WhenDetectingWorkshopId;

public class ForFolderNames
{
    private readonly ModSourceDetector _detector = new();

    [Test]
    [Arguments("3781456854 Upgradeable Backpacks", 3781456854UL)]
    [Arguments("3348894966", 3348894966UL)]
    [Arguments("3469678797 Mod Configuration Menu — Extra", 3469678797UL)]
    [Arguments("123456", 123456UL)]
    [Arguments("123456789012 Twelve digits", 123456789012UL)]
    public async Task AnIdAtTheStart_IsDetected(string folder, ulong expected)
    {
        await Assert.That(_detector.GetWorkshopIdFromFolderName(folder)).IsEqualTo(expected);
    }

    [Test]
    [Arguments("MCM")]
    [Arguments("QM_CentralManagement")]
    [Arguments("12345 Five digits")]
    [Arguments("1234567890123 Thirteen digits")]
    [Arguments("3348894966Title")]
    [Arguments("3348894966_Title")]
    [Arguments(" 3348894966 Leading space")]
    [Arguments("Title 3348894966")]
    [Arguments("٣٣٤٨٨٩٤٩٦٦")]
    [Arguments("")]
    public async Task NoIdAtTheStart_GivesNothing(string folder)
    {
        await Assert.That(_detector.GetWorkshopIdFromFolderName(folder)).IsNull();
    }

    [Test]
    [Arguments("3781456854 Upgradeable Backpacks", "Upgradeable Backpacks")]
    [Arguments("000123456 Name", "Name")]
    [Arguments("3348894966", "")]
    [Arguments("3348894966   Spaced  ", "Spaced")]
    public async Task TheTitle_IsWhatFollowsTheId(string folder, string expected)
    {
        await Assert.That(_detector.GetTitleFromFolderName(folder)).IsEqualTo(expected);
    }

    [Test]
    [Arguments("MCM")]
    [Arguments("12345 Five digits")]
    public async Task WithoutAnId_ThereIsNoTitle(string folder)
    {
        await Assert.That(_detector.GetTitleFromFolderName(folder)).IsNull();
    }
}