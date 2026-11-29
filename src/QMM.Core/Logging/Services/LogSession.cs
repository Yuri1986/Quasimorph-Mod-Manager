using System.IO.Abstractions;

using Microsoft.Extensions.Options;

using QMM.Core.Logging.Abstractions;
using QMM.Core.Logging.Models;
using QMM.Core.Settings.Models;
using QMM.Core.Time.Abstractions;

namespace QMM.Core.Logging.Services;

/// <summary>
/// <see cref="ILogSession" /> computed once when first resolved. Register it as a singleton.
/// </summary>
public sealed class LogSession : ILogSession
{
    public LogSession(
        IClock clock,
        IOptionsMonitor<QmmSettings> settings,
        ILogTargetSelector selector,
        ILogFileNaming naming,
        IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(selector);
        ArgumentNullException.ThrowIfNull(naming);
        ArgumentNullException.ThrowIfNull(fileSystem);

        var current = settings.CurrentValue;
        StartedAt = clock.UtcNow;
        Target = selector.Select(current.LogFolder);
        FilePath = Target.Folder is null ? null : fileSystem.Path.Combine(Target.Folder, naming.FileName(StartedAt));
        FileSizeLimitBytes = current.LogFileSizeLimitBytes;
    }

    /// <inheritdoc />
    public DateTimeOffset StartedAt { get; }

    /// <inheritdoc />
    public LogTarget Target { get; }

    /// <inheritdoc />
    public string? FilePath { get; }

    /// <inheritdoc />
    public long FileSizeLimitBytes { get; }
}