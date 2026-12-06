using System.Reflection;

using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Settings.WhenCloningSettings;

public class ShouldCopyEverySetting
{
    private static readonly PropertyInfo[] Properties =
        [.. typeof(QmmSettings).GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(property => property.CanWrite)];

    [Test]
    public async Task EveryPublicSettableProperty_RoundTrips()
    {
        var original = new QmmSettings();
        foreach (var property in Properties)
        {
            property.SetValue(original, SampleValue(property));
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

    // A value that differs from the default for every property type QmmSettings uses. A new type fails here, so the
    // test is extended with it.
    private static object SampleValue(PropertyInfo property)
    {
        var type = property.PropertyType;
        return type == typeof(string)
            ? $"value of {property.Name}"
            : type == typeof(IReadOnlyList<string>)
            ? new[] { $"first of {property.Name}", $"second of {property.Name}" }
            : type == typeof(bool)
            ? true
            : type == typeof(int)
            ? 42
            : type == typeof(long)
            ? 4_200_000_000L
            : type.IsEnum
            ? Enum.GetValues(type).GetValue(Enum.GetValues(type).Length - 1)!
            : throw new NotSupportedException($"No sample value for {property.Name} ({type.Name}).");
    }
}