using Avalonia.Controls.ApplicationLifetimes;

using Microsoft.Extensions.DependencyInjection;

using NSubstitute;

using QMM.App.DependencyInjection;
using QMM.App.Startup.Models;

namespace QMM.Tests.Unit.Composition;

/// <summary>
/// Builds QMM's real container with a substitute desktop lifetime.
/// </summary>
public abstract class ContainerTestBase
{
    protected static IClassicDesktopStyleApplicationLifetime Lifetime { get; } =
        Substitute.For<IClassicDesktopStyleApplicationLifetime>();

    /// <summary>
    /// The <c>&lt;AppData&gt;</c> used when a test passes no options: a temp folder, never the real one, because
    /// resolving settings reads <c>settings.json</c> and resolving a logger creates the log folder.
    /// </summary>
    protected static string TempAppData { get; } = Path.Combine(Path.GetTempPath(), "qmm-unit", "container-app-data");

    protected static ServiceProvider Build(StartupOptions? options = null) =>
        CompositionRoot.Build(options ?? new StartupOptions(false, TempAppData, false), Lifetime);
}