namespace QMM.Tests.Unit.Library.WhenShowingModDetails;

/// <summary>
/// The details panel's Remove removes the library's selection.
/// </summary>
public class ForRemove : ModDetailsTestBase
{
    [Test]
    public async Task Remove_IsTheLibrarysRemoveOfTheSelection()
    {
        var details = CreateDetails();

        await Assert.That(details.RemoveSelectedCommand).IsSameReferenceAs(Host.RemoveSelectedCommand);
    }
}