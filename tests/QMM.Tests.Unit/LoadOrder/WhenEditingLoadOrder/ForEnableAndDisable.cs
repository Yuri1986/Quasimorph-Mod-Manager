using QMM.Core.Library.Models;
using QMM.Core.LoadOrder.Services;

namespace QMM.Tests.Unit.LoadOrder.WhenEditingLoadOrder;

public class ForEnableAndDisable
{
    private readonly LoadOrderEditor _editor = new();
    private readonly ModLoadOrder _loadOrder = new(["A", "B", "C"], ["B"]);

    [Test]
    public async Task Disabling_AddsTheNameToDisabled_AndKeepsOrder()
    {
        var result = _editor.SetEnabled(_loadOrder, "C", enabled: false);

        await Assert.That(string.Join(",", result.Disabled)).IsEqualTo("B,C");
        await Assert.That(string.Join(",", result.Order)).IsEqualTo("A,B,C");
    }

    [Test]
    public async Task DisablingADisabledMod_ChangesNothing()
    {
        await Assert.That(_editor.SetEnabled(_loadOrder, "B", enabled: false)).IsSameReferenceAs(_loadOrder);
    }

    [Test]
    public async Task Enabling_RemovesEveryEntryOfTheName()
    {
        var result = _editor.SetEnabled(_loadOrder with { Disabled = ["B", "A", "B"] }, "B", enabled: true);

        await Assert.That(string.Join(",", result.Disabled)).IsEqualTo("A");
    }

    [Test]
    public async Task NamesAreCaseSensitive()
    {
        var result = _editor.SetEnabled(_loadOrder, "b", enabled: true);

        await Assert.That(string.Join(",", result.Disabled)).IsEqualTo("B");
    }
}