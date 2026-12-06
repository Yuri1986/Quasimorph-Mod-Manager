using QMM.Core.Host.Abstractions;
using QMM.Tests.E2E.Support.Models;

namespace QMM.Tests.E2E.Support.Services;

/// <summary>
/// Reads the post-release verification job's environment variables: <c>QMM_POST_RELEASE_APP</c> and
/// <c>QMM_POST_RELEASE_VERSION</c>, both required.
/// </summary>
public sealed class PostReleaseSettingsReader
{
    private readonly ISystemEnvironment _environment;

    public PostReleaseSettingsReader(ISystemEnvironment environment)
    {
        _environment = environment;
    }

    /// <summary>
    /// Reads the settings.
    /// </summary>
    /// <exception cref="InvalidOperationException">When one is missing, or the app doesn't exist.</exception>
    public PostReleaseSettings Read()
    {
        var app = Required("QMM_POST_RELEASE_APP");
        return File.Exists(app)
            ? new PostReleaseSettings(Path.GetFullPath(app), Required("QMM_POST_RELEASE_VERSION"))
            : throw new InvalidOperationException($"QMM_POST_RELEASE_APP ({app}) doesn't exist.");
    }

    private string Required(string name) =>
        _environment.GetEnvironmentVariable(name) is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException(
                $"Set {name} (see the post-release verification job in .github/workflows/post-release.yml).");
}