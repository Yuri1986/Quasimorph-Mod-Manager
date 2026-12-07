namespace QMM.Tests.Unit.Library.WhenShowingModDetails;

/// <summary>
/// The duplicate warning's "Keep this copy": the other copies of the shown mod go through the removal workflow
/// together (one guard check, one confirmation), and the library scans again once any was removed.
/// </summary>
public class ForKeepThisCopy : ModDetailsTestBase
{
    [Test]
    public async Task RemovesEveryOtherCopyTogether_ThenScansOnce()
    {
        var details = CreateDetails();
        var keep = AddRow(Fixture.Mod("A", "Same"));
        AddRow(Fixture.Mod("B", "Same"));
        AddRow(Fixture.Mod("C", "Other"));
        AddRow(Fixture.Mod("D", "Same"));
        details.Show(keep);

        await details.KeepThisCopyCommand.ExecuteAsync(null);

        await Assert.That(Removal.Requests).IsEmpty();
        await Assert.That(Removal.BatchRequests.Single().Select(mod => mod.Folder)).IsEquivalentTo(["B", "D"]);
        await Assert.That(Host.RescanCount).IsEqualTo(1);
    }

    [Test]
    public async Task ACancelledRemoval_AsksOnce_WithoutAScan()
    {
        var details = CreateDetails();
        var keep = AddRow(Fixture.Mod("A", "Same"));
        AddRow(Fixture.Mod("B", "Same"));
        AddRow(Fixture.Mod("D", "Same"));
        details.Show(keep);
        Removal.Result = false;

        await details.KeepThisCopyCommand.ExecuteAsync(null);

        await Assert.That(Removal.BatchRequests.Single().Select(mod => mod.Folder)).IsEquivalentTo(["B", "D"]);
        await Assert.That(Host.RescanCount).IsEqualTo(0);
    }

    [Test]
    public async Task DoesNothing_ForAModWithoutManifest()
    {
        var details = CreateDetails();
        var keep = AddRow(Fixture.WithoutManifest("A"));
        AddRow(Fixture.WithoutManifest("B"));
        details.Show(keep);

        await details.KeepThisCopyCommand.ExecuteAsync(null);

        await Assert.That(Removal.Requests).IsEmpty();
        await Assert.That(Removal.BatchRequests).IsEmpty();
        await Assert.That(Host.RescanCount).IsEqualTo(0);
    }
}