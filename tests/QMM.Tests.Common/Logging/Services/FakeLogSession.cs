using QMM.Core.Logging.Abstractions;
using QMM.Core.Logging.Models;

namespace QMM.Tests.Common.Logging.Services;

/// <summary>
/// <see cref="ILogSession" /> with a settable target.
/// </summary>
public sealed class FakeLogSession : ILogSession
{
    /// <inheritdoc />
    public DateTimeOffset StartedAt { get; set; } = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

    /// <inheritdoc />
    public LogTarget Target { get; set; } = new(null, LogTargetStatus.None, "No log folder.");

    /// <inheritdoc />
    public string? FilePath { get; set; }

    /// <inheritdoc />
    public long FileSizeLimitBytes { get; set; } = 10 * 1024 * 1024;
}