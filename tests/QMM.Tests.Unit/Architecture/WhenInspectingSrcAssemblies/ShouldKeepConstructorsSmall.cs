using System.Reflection;

namespace QMM.Tests.Unit.Architecture.WhenInspectingSrcAssemblies;

/// <summary>
/// No class in the src assemblies takes more than <see cref="Limit" /> parameters in a public or internal constructor
/// (ADR 0019). Today's larger classes are a ratchet: each keeps its current count as its own ceiling, and an entry is
/// removed once the class is back under the limit.
/// </summary>
public class ShouldKeepConstructorsSmall : ArchitectureTestBase
{
    private const int Limit = 10;

    private const string Advice = "Split the class, or ask Jerzy to approve an allow-list entry.";

    // Measured on 2026-12-08; none approved as permanent, each is a ceiling that may only come down.
    private static readonly Dictionary<string, int> Allowed = new(StringComparer.Ordinal)
    {
        ["QMM.Core.Installation.Services.ModInstaller"] = 14,
        ["QMM.App.Library.ViewModels.LibraryViewModel"] = 15,
        ["QMM.App.WorkshopBrowser.ViewModels.WorkshopBrowserViewModel"] = 13,
        ["QMM.App.Queue.ViewModels.DownloadQueueViewModel"] = 13,
        ["QMM.App.Shell.ViewModels.MainWindowViewModel"] = 12,
        ["QMM.App.SelfUpdate.Services.SelfUpdateWorkflow"] = 11,
    };

    [Test]
    public async Task ForEveryClass()
    {
        var offenders = Largest()
            .Where(pair => pair.Value > Allowed.GetValueOrDefault(pair.Key, Limit))
            .Select(pair => $"{pair.Key}: {pair.Value} parameters (ceiling {Allowed.GetValueOrDefault(pair.Key, Limit)})")
            .ToList();

        await Assert.That(offenders).IsEmpty().Because($"a constructor has at most {Limit} parameters. {Advice}");
    }

    [Test]
    public async Task ForUnusedAllowListEntries()
    {
        var largest = Largest();
        var stale = Allowed
            .Where(entry => largest.GetValueOrDefault(entry.Key) < entry.Value)
            .Select(entry => $"{entry.Key}: allowed {entry.Value}, now {largest.GetValueOrDefault(entry.Key)}")
            .ToList();

        await Assert.That(stale).IsEmpty()
            .Because("a ceiling comes down with the class: lower it, or remove the entry once the class is within the limit");
    }

    private static Dictionary<string, int> Largest() =>
        AllSourceTypes()
            .Where(type => type.IsClass || (type.IsValueType && !type.IsEnum))
            .Select(type => (Name: type.FullName!, Count: type
                .GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                .Where(c => c.IsPublic || c.IsAssembly || c.IsFamilyOrAssembly)
                .Select(c => c.GetParameters().Length)
                .DefaultIfEmpty(0)
                .Max()))
            .Where(pair => pair.Count > Limit || Allowed.ContainsKey(pair.Name))
            .ToDictionary(pair => pair.Name, pair => pair.Count, StringComparer.Ordinal);
}