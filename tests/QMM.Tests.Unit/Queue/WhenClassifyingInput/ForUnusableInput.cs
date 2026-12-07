using QMM.Core.GitHub.Services;
using QMM.Core.Http.Services;
using QMM.Core.Queue.Models;
using QMM.Core.Queue.Services;
using QMM.Core.Workshop.Services;

namespace QMM.Tests.Unit.Queue.WhenClassifyingInput;

public class ForUnusableInput
{
    private readonly ModInputClassifier _classifier = new(new WorkshopUrls(new QueryStringReader()), new GitHubUrls());

    [Test]
    [Arguments("0", ModInputClassifier.InvalidIdReason)]
    [Arguments("99999999999999999999999", ModInputClassifier.InvalidIdReason)]
    [Arguments("Double Backpack Size", ModInputClassifier.UnknownReason)]
    [Arguments("3348894966x", ModInputClassifier.UnknownReason)]
    [Arguments("https://example.com/sharedfiles/filedetails/?id=3348894966", ModInputClassifier.UnknownReason)]
    [Arguments("ftp://steamcommunity.com/sharedfiles/filedetails/?id=3348894966", ModInputClassifier.UnknownReason)]
    [Arguments("https://steamcommunity.com/app/2059170/workshop/", ModInputClassifier.NotWorkshopItemReason)]
    [Arguments("https://steamcommunity.com/sharedfiles/filedetails/?id=abc", ModInputClassifier.NotWorkshopItemReason)]
    [Arguments("https://steamcommunity.com/sharedfiles/filedetails/", ModInputClassifier.NotWorkshopItemReason)]
    public async Task ItIsRejected_WithItsReason(string text, string reason)
    {
        var result = _classifier.Classify(text).Single();

        await Assert.That(result.Kind).IsEqualTo(ModInputKind.Rejected);
        await Assert.That(result.Reason).IsEqualTo(reason);
        await Assert.That(result.WorkshopId).IsNull();
    }

    [Test]
    public async Task ARejectedLine_DoesNotStopTheOthers()
    {
        var kinds = string.Join(" ", _classifier.Classify("nope\n3348894966").Select(input => input.Kind));

        await Assert.That(kinds).IsEqualTo("Rejected Workshop");
    }
}