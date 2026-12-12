using QMM.Core.ModLists.Models;

namespace QMM.Tests.Unit.ModLists.WhenComparingListNames;

/// <summary>
/// Spec "Mod lists": list names are unique ignoring case, and every comparison of list names uses that one rule.
/// </summary>
public class ForModList
{
    [Test]
    [Arguments("Hunger")]
    [Arguments("hunger")]
    [Arguments("HUNGER")]
    public async Task ANameThatDiffersOnlyInCase_NamesTheSameList(string name)
    {
        var list = new ModList("Hunger", []);

        await Assert.That(list.IsNamed(name)).IsTrue();
        await Assert.That(ModList.NameComparer.Equals(list.Name, name)).IsTrue();
        await Assert.That(ModList.NameComparer.GetHashCode(list.Name)).IsEqualTo(ModList.NameComparer.GetHashCode(name));
    }

    [Test]
    [Arguments("Hunger2")]
    [Arguments("Hunger ")]
    [Arguments("")]
    [Arguments(null)]
    public async Task AnotherName_NamesAnotherList(string? name)
    {
        var list = new ModList("Hunger", []);

        await Assert.That(list.IsNamed(name)).IsFalse();
    }
}