using System.Reflection;

using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Settings.WhenCloningSettings;

public class ShouldCopyEverySetting
{
    private static readonly PropertyInfo[] Properties =
        [.. typeof(QmmSettings).GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(property => property.CanWrite)];

    private readonly SettingSampleValues _samples = new();

    [Test]
    public async Task EveryPublicSettableProperty_RoundTrips()
    {
        var original = new QmmSettings();
        foreach (var property in Properties)
        {
            property.SetValue(original, SettingSampleValues.For(property));
        }

        var clone = original.Clone();

        foreach (var property in Properties)
        {
            var expected = property.GetValue(original);
            var actual = property.GetValue(clone);
            if (expected is IEnumerable<string> list)
            {
                await Assert.That(((IEnumerable<string>)actual!).SequenceEqual(list)).IsTrue().Because(property.Name);
            }
            else
            {
                await Assert.That(actual).IsEqualTo(expected).Because(property.Name);
            }
        }
    }

    [Test]
    public async Task TheProcessNameList_IsNotShared()
    {
        var original = new QmmSettings { GameProcessNames = ["Quasimorph"] };

        var clone = original.Clone();

        await Assert.That(clone.GameProcessNames).IsNotSameReferenceAs(original.GameProcessNames);
        await Assert.That(clone).IsNotSameReferenceAs(original);
    }
}