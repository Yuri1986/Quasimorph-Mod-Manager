using QMM.Core.Host.Abstractions;
using QMM.Tests.E2E.Support.Models;

namespace QMM.Tests.E2E.Support.Services;

/// <summary>
/// Reads the package life-cycle job's environment variables: <c>QMM_PACKAGE_APP</c>, <c>QMM_PACKAGE_FEED</c>,
/// <c>QMM_PACKAGE_NEW_VERSION</c> and <c>QMM_PACKAGE_APP_DATA</c>, all required.
/// </summary>
public sealed class PackageTestSettingsReader
{
    private readonly ISystemEnvironment _environment;

    public PackageTestSettingsReader(ISystemEnvironment environment)
    {
        _environment = environment;
    }

    /// <summary>
    /// Reads the settings.
    /// </summary>
    /// <exception cref="InvalidOperationException">When one is missing, or the app or feed doesn't exist.</exception>
    public PackageTestSettings Read()
    {
        var app = Required("QMM_PACKAGE_APP");
        var feed = Required("QMM_PACKAGE_FEED");
        return !File.Exists(app) || !Directory.Exists(feed)
            ? throw new InvalidOperationException($"QMM_PACKAGE_APP ({app}) or QMM_PACKAGE_FEED ({feed}) doesn't exist.")
            : new PackageTestSettings(
            Path.GetFullPath(app),
            Path.GetFullPath(feed),
            Required("QMM_PACKAGE_NEW_VERSION"),
            Path.GetFullPath(Required("QMM_PACKAGE_APP_DATA")));
    }

    private string Required(string name) =>
        _environment.GetEnvironmentVariable(name) is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException(
                $"Set {name} (see the package life-cycle job in .github/workflows/packages.yml).");
}