using System.Reflection;

namespace QMM.Tests.Unit.Architecture.WhenInspectingSrcAssemblies;

/// <summary>
/// Which way the three src assemblies and their folders may depend on each other, by the types named in signatures
/// (ADR 0019). A new allow-list entry needs Jerzy's approval; an entry that is no longer needed fails the test.
/// </summary>
public class ShouldKeepDependencyDirection : ArchitectureTestBase
{
    private const string AskJerzy = "Move the dependency behind an abstraction, or ask Jerzy to approve an allow-list entry.";

    private static readonly Dictionary<string, string> AllowedServicesToViews = new(StringComparer.Ordinal)
    {
        ["QMM.App.Theme.Services.AvaloniaAppearance"] =
            "paints the accent brushes into the QmmTheme styles, which live in Theme/Views as AXAML",
    };

    // QMM.App services open, create and decorate view models of their own concern (openers, factories, the dialog
    // service), so only a view model of another concern counts. Core and Platform can't reach view models at all.
    private static readonly Dictionary<string, string> AllowedServicesToOtherConcernViewModels = new(StringComparer.Ordinal)
    {
        ["QMM.App.Startup.Services.DownloadQueueStartupStep"] = "a startup step that loads the queue's view model",
        ["QMM.App.Startup.Services.LibraryStartupStep"] = "a startup step that loads the library's view model",
        ["QMM.App.Startup.Services.ModListsStartupStep"] = "a startup step that loads the mod list menu's view model",
        ["QMM.App.Startup.Services.StartupSequence"] = "starts the update check of the mod updates view model",
    };

    private static readonly Dictionary<string, string> AllowedModelsToServicesOrViewModels = new(StringComparer.Ordinal)
    {
        ["QMM.App.Settings.Models.SettingEditorSet"] = "the typed set of a settings form's editor view models",
    };

    [Test]
    public async Task ForCoreAssemblyReferences()
    {
        var offenders = ForbiddenReferences(CoreAssembly, PlatformAssembly, AppAssembly);

        await Assert.That(offenders).IsEmpty().Because("QMM.Core references no Avalonia, QMM.Platform or QMM.App");
    }

    [Test]
    public async Task ForPlatformAssemblyReferences()
    {
        var offenders = ForbiddenReferences(PlatformAssembly, AppAssembly);

        await Assert.That(offenders).IsEmpty().Because("QMM.Platform references no Avalonia or QMM.App");
    }

    [Test]
    public async Task ForWindowsAndLinuxPlatformCode()
    {
        var offenders = SourceTypes(PlatformAssembly)
            .SelectMany(type => ReferencedTypes(type)
                .Where(used => Os(type) is { } os && Os(used) is { } usedOs && os != usedOs)
                .Select(used => $"{type.FullName} -> {used.FullName}"))
            .ToList();

        await Assert.That(offenders).IsEmpty().Because($"Windows and Linux code don't use each other. {AskJerzy}");
    }

    [Test]
    public async Task ForServicesUsingViews()
    {
        var offenders = Offenders(ServicesUsingViews(), AllowedServicesToViews);

        await Assert.That(offenders).IsEmpty().Because($"services don't use views. {AskJerzy}");
    }

    [Test]
    public async Task ForServicesUsingViewModelsOfAnotherConcern()
    {
        var offenders = Offenders(ServicesUsingOtherConcernViewModels(), AllowedServicesToOtherConcernViewModels);

        await Assert.That(offenders).IsEmpty().Because($"services use only view models of their own concern. {AskJerzy}");
    }

    [Test]
    public async Task ForModelsUsingServicesViewModelsOrViews()
    {
        var offenders = Offenders(ModelsUsingServicesOrUi(), AllowedModelsToServicesOrViewModels);

        await Assert.That(offenders).IsEmpty().Because($"models don't use services, view models or views. {AskJerzy}");
    }

    [Test]
    public async Task ForUnusedAllowListEntries()
    {
        var stale = Stale(ServicesUsingViews(), AllowedServicesToViews)
            .Concat(Stale(ServicesUsingOtherConcernViewModels(), AllowedServicesToOtherConcernViewModels))
            .Concat(Stale(ModelsUsingServicesOrUi(), AllowedModelsToServicesOrViewModels))
            .ToList();

        await Assert.That(stale).IsEmpty().Because("an allow-list entry that is no longer needed is removed");
    }

    private static List<string> ForbiddenReferences(Assembly assembly, params Assembly[] forbidden)
    {
        var names = forbidden.Select(f => f.GetName().Name).ToHashSet(StringComparer.Ordinal);
        return [.. assembly.GetReferencedAssemblies()
            .Select(reference => reference.Name ?? string.Empty)
            .Where(name => names.Contains(name) || name == "Avalonia" ||
                name.StartsWith("Avalonia.", StringComparison.Ordinal))];
    }

    private static List<(Type Type, Type Used)> ServicesUsingViews() =>
        Uses(type => InNamespace(type, "Services"), (_, used) => InNamespace(used, "Views"));

    private static List<(Type Type, Type Used)> ServicesUsingOtherConcernViewModels() =>
        Uses(type => InNamespace(type, "Services"),
            (type, used) => InNamespace(used, "ViewModels") && Concern(type) != Concern(used));

    private static List<(Type Type, Type Used)> ModelsUsingServicesOrUi() =>
        Uses(type => InNamespace(type, "Models"),
            (_, used) => InNamespace(used, "Services") || InNamespace(used, "ViewModels") || InNamespace(used, "Views"));

    private static List<(Type Type, Type Used)> Uses(Func<Type, bool> from, Func<Type, Type, bool> forbidden) =>
        [.. AllSourceTypes()
            .Where(from)
            .SelectMany(type => ReferencedTypes(type)
                .Where(used => IsQmm(used) && forbidden(type, used))
                .Select(used => (type, used)))];

    private static List<string> Offenders(List<(Type Type, Type Used)> uses, Dictionary<string, string> allowed) =>
        [.. uses.Where(use => !allowed.ContainsKey(use.Type.FullName!)).Select(use => $"{use.Type.FullName} -> {use.Used.FullName}")];

    private static IEnumerable<string> Stale(List<(Type Type, Type Used)> uses, Dictionary<string, string> allowed)
    {
        var offending = uses.Select(use => use.Type.FullName!).ToHashSet(StringComparer.Ordinal);
        return allowed.Keys.Where(entry => !offending.Contains(entry));
    }

    private static bool IsQmm(Type type) => type.Namespace?.StartsWith("QMM.", StringComparison.Ordinal) == true;

    /// <summary>
    /// The concern folder: the namespace part after the project, <c>Library</c> in <c>QMM.App.Library.Services</c>.
    /// </summary>
    private static string Concern(Type type) => type.Namespace!.Split('.') is { Length: > 2 } parts ? parts[2] : string.Empty;

    private static string? Os(Type type) =>
        type.Namespace switch
        {
            { } ns when ns.StartsWith("QMM.Platform.Windows", StringComparison.Ordinal) => "Windows",
            { } ns when ns.StartsWith("QMM.Platform.Linux", StringComparison.Ordinal) => "Linux",
            _ => null,
        };
}