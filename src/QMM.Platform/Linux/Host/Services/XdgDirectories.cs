using QMM.Core.Host.Abstractions;
using QMM.Core.Host.Exceptions;

namespace QMM.Platform.Linux.Host.Services;

/// <summary>
/// <see cref="IXdgDirectories" /> read from <see cref="ISystemEnvironment" />. It only combines environment values,
/// so it also runs (and is tested) on Windows.
/// </summary>
public sealed class XdgDirectories : IXdgDirectories
{
    private readonly ISystemEnvironment _environment;

    public XdgDirectories(ISystemEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(environment);
        _environment = environment;
    }

    /// <inheritdoc />
    public string Home => _environment.GetFolderPath(Environment.SpecialFolder.UserProfile) is { Length: > 0 } home
        ? home
        : throw new HomeFolderNotFoundException();

    /// <inheritdoc />
    public string DataHome => FromVariable("XDG_DATA_HOME") ?? Path.Combine(Home, ".local", "share");

    /// <inheritdoc />
    public string ConfigHome => FromVariable("XDG_CONFIG_HOME") ?? Path.Combine(Home, ".config");

    /// <inheritdoc />
    public string CacheHome => FromVariable("XDG_CACHE_HOME") ?? Path.Combine(Home, ".cache");

    /// <inheritdoc />
    public string StateHome => FromVariable("XDG_STATE_HOME") ?? Path.Combine(Home, ".local", "state");

    // The XDG Base Directory spec: a relative path is invalid and must be ignored.
    private string? FromVariable(string name) =>
        _environment.GetEnvironmentVariable(name) is { Length: > 0 } path && Path.IsPathFullyQualified(path)
            ? path
            : null;
}