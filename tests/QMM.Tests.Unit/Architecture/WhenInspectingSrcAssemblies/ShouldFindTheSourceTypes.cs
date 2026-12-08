namespace QMM.Tests.Unit.Architecture.WhenInspectingSrcAssemblies;

/// <summary>
/// The other architecture checks pass when they find nothing to look at, so this one fails when a rename (an assembly,
/// a namespace prefix, a folder name) empties what they scan.
/// </summary>
public class ShouldFindTheSourceTypes : ArchitectureTestBase
{
    [Test]
    public async Task ForEachSrcAssembly()
    {
        foreach (var assembly in SrcAssemblies)
        {
            await Assert.That(SourceTypes(assembly).Count()).IsGreaterThan(0)
                .Because($"{assembly.GetName().Name} must have types in a QMM. namespace");
        }
    }

    [Test]
    [Arguments("Windows")]
    [Arguments("Linux")]
    [Arguments("Shared")]
    public async Task ForEachPlatformFolder(string folder)
    {
        var count = SourceTypes(PlatformAssembly).Count(type => InNamespace(type, folder));

        await Assert.That(count).IsGreaterThan(0);
    }

    [Test]
    [Arguments("Services")]
    [Arguments("Models")]
    [Arguments("ViewModels")]
    [Arguments("Views")]
    public async Task ForEachKindOfFolder(string folder)
    {
        var count = AllSourceTypes().Count(type => InNamespace(type, folder));

        await Assert.That(count).IsGreaterThan(0);
    }
}