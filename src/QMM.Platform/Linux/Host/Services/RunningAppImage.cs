using QMM.Core.Host.Abstractions;

namespace QMM.Platform.Linux.Host.Services;

/// <summary>
/// <see cref="IRunningAppImage" /> read from <see cref="ISystemEnvironment" />. It only checks an environment value, so
/// it also runs (and is tested) on Windows.
/// </summary>
public sealed class RunningAppImage : IRunningAppImage
{
    private readonly ISystemEnvironment _environment;

    public RunningAppImage(ISystemEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(environment);
        _environment = environment;
    }

    /// <inheritdoc />
    public string? FilePath =>
        _environment.GetEnvironmentVariable("APPIMAGE") is { Length: > 0 } path && Path.IsPathFullyQualified(path)
            ? path
            : null;
}