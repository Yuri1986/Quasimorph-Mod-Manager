using System.Reflection;
using System.Runtime.CompilerServices;

using QMM.Core.Versioning.Models;

namespace QMM.Tests.Unit.Architecture.WhenInspectingSrcAssemblies;

/// <summary>
/// Every non-record type in the src assemblies that writes its own <see cref="object.Equals(object)" /> has a sample
/// pair here: two instances built from different input that must be equal (ADR 0019).
/// </summary>
public class ShouldHonourEqualityContract : ArchitectureTestBase
{
    private static readonly Dictionary<Type, Func<(object First, object Second)>> SamplePairs = new()
    {
        [typeof(SemanticVersion)] = () => (Version("1.0.0-rc.1"), Version("v1.0.0-rc.01+build.7")),
    };

    [Test]
    public async Task ForEveryTypeWithItsOwnEquals()
    {
        var missing = AllSourceTypes()
            .Where(DeclaresOwnEquals)
            .Where(type => !SamplePairs.ContainsKey(type))
            .Select(type => type.FullName)
            .ToList();

        await Assert.That(missing).IsEmpty()
            .Because("each type that overrides Equals(object) needs an equal sample pair in SamplePairs: add one");
    }

    [Test]
    public async Task ForSamplePairsOfTypesWithoutTheirOwnEquals()
    {
        var found = AllSourceTypes().Where(DeclaresOwnEquals).ToHashSet();
        var stale = SamplePairs.Keys.Where(type => !found.Contains(type)).Select(type => type.FullName).ToList();

        await Assert.That(found).IsNotEmpty()
            .Because("the search for types that override Equals(object) must find something, or this check tests nothing");
        await Assert.That(stale).IsEmpty()
            .Because("a sample pair for a type that no longer overrides Equals(object) should be removed");
    }

    [Test]
    public async Task ForEverySamplePair()
    {
        var broken = new List<string>();
        foreach (var (type, build) in SamplePairs)
        {
            var (first, second) = build();
            if (first.GetType() != type || second.GetType() != type)
            {
                broken.Add($"{type.FullName}: the pair isn't of this type");
            }
            else if (!first.Equals(second) || !second.Equals(first))
            {
                broken.Add($"{type.FullName}: Equals isn't true both ways");
            }
            else if (first.GetHashCode() != second.GetHashCode())
            {
                broken.Add($"{type.FullName}: equal instances have different hash codes");
            }
        }

        await Assert.That(broken).IsEmpty();
    }

    private static bool DeclaresOwnEquals(Type type)
    {
        var equals = type.GetMethod(nameof(Equals), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly,
            [typeof(object)]);

        // A record's Equals(object) is synthesized by the compiler and marked as such.
        return equals is not null && !equals.IsDefined(typeof(CompilerGeneratedAttribute), false);
    }

    private static SemanticVersion Version(string text) =>
        SemanticVersion.TryParse(text, out var version) ? version : throw new FormatException(text);
}