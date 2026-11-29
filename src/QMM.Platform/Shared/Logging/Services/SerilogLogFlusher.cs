using QMM.Core.Logging.Abstractions;

using Serilog.Extensions.Logging;

namespace QMM.Platform.Shared.Logging.Services;

/// <summary>
/// <see cref="ILogFlusher" /> that disposes the Serilog provider, which flushes and closes the log file.
/// </summary>
public sealed class SerilogLogFlusher : ILogFlusher
{
    private readonly SerilogLoggerProvider _provider;

    public SerilogLogFlusher(SerilogLoggerProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        _provider = provider;
    }

    /// <inheritdoc />
    public void FlushAndClose() => _provider.Dispose();
}